import { config } from '../config';

interface OrderItemView {
  productId: string;
  qty: number;
  product?: { name?: string; price?: number };
}

interface OrderView {
  id: string;
  customerName?: string;
  phone?: string;
  email?: string;
  courier?: string;
  resi?: string | null;
  address?: string;
  paymentMethod?: string;
  subtotal?: number;
  shippingFee?: number;
  total: number;
  status: string;
  createdAt?: string;
  items: OrderItemView[];
}

function escapeHtml(value: unknown): string {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function formatRupiah(amount: number): string {
  return new Intl.NumberFormat('id-ID', {
    style: 'currency',
    currency: 'IDR',
    maximumFractionDigits: 0,
  }).format(amount || 0);
}

/**
 * Mengelola modal Riwayat Pesanan agar bisa dibuka di halaman mana saja
 * (index.html maupun bantuan.html) tanpa pindah halaman.
 */
export class SharedHistoryModal {
  static mount(): void {
    if (!document.getElementById('history-modal')) {
      document.body.insertAdjacentHTML('beforeend', SharedHistoryModal.modalHTML());
    }

    const w = window as unknown as Record<string, unknown>;
    if (typeof w.openHistoryModal !== 'function') {
      w.openHistoryModal = (e?: Event) => {
        void SharedHistoryModal.open(e);
      };
    }
    if (typeof w.closeHistoryModal !== 'function') {
      w.closeHistoryModal = () => SharedHistoryModal.close();
    }
    if (typeof w.searchHistoryByEmail !== 'function') {
      w.searchHistoryByEmail = () => {
        void SharedHistoryModal.searchByEmail();
      };
    }
    if (typeof w.showReceiptById !== 'function') {
      w.showReceiptById = (id: string) => {
        void SharedHistoryModal.showReceiptById(id);
      };
    }
    if (typeof w.goToOrderTrackFromHistory !== 'function') {
      w.goToOrderTrackFromHistory = (id: string, email: string) => {
        SharedHistoryModal.goToTrack(id, email);
      };
    }
    if (typeof w.goToOrderReviewFromHistory !== 'function') {
      w.goToOrderReviewFromHistory = () => {
        SharedHistoryModal.goToReview();
      };
    }
    if (typeof w.resumeMidtransPayment !== 'function') {
      w.resumeMidtransPayment = (id: string) => {
        void SharedHistoryModal.resumePayment(id);
      };
    }
  }

  private static modalHTML(): string {
    return `
      <div id="history-modal" class="custom-modal-backdrop" style="display:none;" onclick="if(event.target===this) closeHistoryModal()">
        <div class="custom-modal-card" style="max-width: 680px;">
          <div class="modal-header">
            <div style="display:flex; align-items:center; gap:8px;">
              <svg class="icon" style="width:22px; height:22px; color:var(--primary,#F97316);"><use href="#i-receipt" /></svg>
              <h3 style="font-size:1.15rem; font-weight:700;">Riwayat Pesanan Saya</h3>
            </div>
            <button type="button" class="modal-close-btn" onclick="closeHistoryModal()">✕</button>
          </div>
          <div class="modal-body" style="padding:1.25rem 1.5rem;">
            <p style="font-size:0.85rem; color:var(--text-muted,#6B7280); margin:0 0 14px;">
              Daftar pesanan yang pernah kamu checkout di MeowPlace. Kamu bisa melihat ulang struk pembelian, melacak status paket, atau memberi review.
            </p>
            <div style="display:flex; gap:8px; margin-bottom:1.25rem;">
              <input type="email" id="hist-email-input" placeholder="Masukkan email saat checkout..." class="modal-input" style="flex:1;">
              <button type="button" class="btn btn-primary btn-sm" onclick="searchHistoryByEmail()" style="white-space:nowrap; padding:8px 16px;">
                Cari Pesanan
              </button>
            </div>
            <div id="history-orders-container" style="max-height: 480px; overflow-y: auto; display: flex; flex-direction: column; gap: 12px;"></div>
          </div>
        </div>
      </div>
    `;
  }

  static async open(e?: Event): Promise<void> {
    if (e) e.preventDefault();
    const modal = document.getElementById('history-modal');
    if (!modal) return;

    const emailInput = document.getElementById('hist-email-input') as HTMLInputElement | null;
    const savedEmail = localStorage.getItem('meow_last_email') || '';
    if (emailInput && !emailInput.value && savedEmail) {
      emailInput.value = savedEmail;
    }

    modal.style.display = 'flex';

    let localOrders: OrderView[] = [];
    try {
      localOrders = JSON.parse(localStorage.getItem('meow_order_history') || '[]') as OrderView[];
    } catch {
      localOrders = [];
    }

    if (savedEmail) {
      await SharedHistoryModal.searchByEmail();
    } else if (localOrders.length > 0) {
      const refreshed = await Promise.all(
        localOrders.map(async (localOrder) => {
          try {
            const res = await fetch(`${config.apiBaseUrl}/orders/${encodeURIComponent(localOrder.id)}`);
            return res.ok ? ((await res.json()) as OrderView) : localOrder;
          } catch {
            return localOrder;
          }
        }),
      );
      localStorage.setItem('meow_order_history', JSON.stringify(refreshed));
      SharedHistoryModal.renderCards(refreshed);
    } else {
      SharedHistoryModal.renderCards(localOrders);
    }
  }

  static close(): void {
    const modal = document.getElementById('history-modal');
    if (modal) modal.style.display = 'none';
  }

  static async searchByEmail(): Promise<void> {
    const emailInput = document.getElementById('hist-email-input') as HTMLInputElement | null;
    const email = emailInput?.value.trim() || '';
    const container = document.getElementById('history-orders-container');
    if (!container) return;

    if (!email) {
      let localOrders: OrderView[] = [];
      try {
        localOrders = JSON.parse(localStorage.getItem('meow_order_history') || '[]') as OrderView[];
      } catch {
        localOrders = [];
      }
      SharedHistoryModal.renderCards(localOrders);
      return;
    }

    container.innerHTML = '<p style="text-align:center; padding:1.5rem; color:#6B7280;">Memuat riwayat pesanan dari database…</p>';

    try {
      const res = await fetch(`${config.apiBaseUrl}/orders/history?email=${encodeURIComponent(email)}`);
      if (!res.ok) throw new Error('Gagal memuat pesanan');
      const orders = (await res.json()) as OrderView[];
      localStorage.setItem('meow_last_email', email);
      if (orders.length > 0) {
        localStorage.setItem('meow_order_history', JSON.stringify(orders));
      }
      SharedHistoryModal.renderCards(orders);
    } catch {
      let localOrders: OrderView[] = [];
      try {
        localOrders = JSON.parse(localStorage.getItem('meow_order_history') || '[]') as OrderView[];
      } catch {
        localOrders = [];
      }
      SharedHistoryModal.renderCards(localOrders);
    }
  }

  private static renderCards(orders: OrderView[]): void {
    const container = document.getElementById('history-orders-container');
    if (!container) return;

    if (!orders || orders.length === 0) {
      container.innerHTML = `
        <div style="text-align:center; padding: 2.5rem 1rem;">
          <span style="font-size:3rem; display:block; margin-bottom:10px;">📦</span>
          <h4 style="font-size:1.1rem; font-weight:700; margin-bottom:6px;">Belum Ada Riwayat Pesanan</h4>
          <p style="font-size:0.85rem; color:#6B7280; margin-bottom:16px;">Semua pesanan yang kamu buat di MeowPlace akan tersimpan otomatis di sini.</p>
          <button class="btn btn-primary btn-sm" onclick="closeHistoryModal()">Tutup</button>
        </div>
      `;
      return;
    }

    container.innerHTML = orders
      .map((o) => {
        const dt = new Date(o.createdAt || Date.now()).toLocaleDateString('id-ID', {
          day: 'numeric',
          month: 'short',
          year: 'numeric',
          hour: '2-digit',
          minute: '2-digit',
        });
        const itemsList = (o.items || [])
          .map((i) => {
            const pName = i.product?.name || i.productId;
            return `<div style="font-size:0.83rem; color:#374151;">• ${escapeHtml(pName)} <strong>(${i.qty}×)</strong></div>`;
          })
          .join('');
        const safeId = escapeHtml(o.id);
        const safeEmail = escapeHtml(o.email || '');

        return `
          <div style="border: 1px solid #E5E7EB; border-radius: 12px; padding: 14px 16px; background: #FFF; box-shadow: 0 1px 3px rgba(0,0,0,0.03);">
            <div style="display:flex; justify-content:space-between; align-items:flex-start; margin-bottom:8px; flex-wrap:wrap; gap:6px;">
              <div>
                <span style="font-size:0.72rem; color:#6B7280; text-transform:uppercase;">Nomor Pesanan</span>
                <div style="font-size:1.05rem; font-weight:700; color:var(--primary,#F97316);">${safeId}</div>
                <span style="font-size:0.75rem; color:#6B7280;">📅 ${dt}</span>
              </div>
              <span class="status-badge status-${escapeHtml(o.status)}">${escapeHtml(o.status)}</span>
            </div>

            <div style="margin: 8px 0; background: #FDFBF7; padding: 8px 12px; border-radius: 8px; border: 1px solid #FED7AA;">
              ${itemsList}
            </div>

            <div style="font-size:0.78rem; color:#4B5563; display:flex; flex-wrap:wrap; gap:10px; margin-bottom:6px;">
              <span>🚚 ${escapeHtml(o.courier || 'Kurir MeowPlace')}</span>
              ${o.resi ? `<span>📦 Resi: <strong>${escapeHtml(o.resi)}</strong></span>` : ''}
            </div>

            <div style="display:flex; justify-content:space-between; align-items:center; border-top:1px dashed #E5E7EB; padding-top:10px; margin-top:8px; flex-wrap:wrap; gap:8px;">
              <div>
                <span style="font-size:0.72rem; color:#6B7280;">Total Belanja (${escapeHtml(o.paymentMethod || 'QRIS')})</span>
                <div style="font-weight:700; font-size:1rem; color:#2B1B12;">${formatRupiah(o.total)}</div>
              </div>
              <div style="display:flex; gap:6px;">
                ${o.status === 'dibuat' ? `<button class="btn btn-primary btn-sm" onclick="resumeMidtransPayment('${safeId}')">💳 Bayar</button>` : ''}
                <button class="btn btn-outline btn-sm" onclick="showReceiptById('${safeId}')">🧾 Struk</button>
                <button class="btn btn-outline btn-sm" onclick="goToOrderTrackFromHistory('${safeId}', '${safeEmail}')">🚚 Lacak</button>
                ${o.status === 'sampai' ? `<button class="btn btn-primary btn-sm" onclick="goToOrderReviewFromHistory()">⭐ Ulas</button>` : ''}
              </div>
            </div>
          </div>
        `;
      })
      .join('');
  }

  static async showReceiptById(orderId: string): Promise<void> {
    try {
      const res = await fetch(`${config.apiBaseUrl}/orders/${encodeURIComponent(orderId)}`);
      if (!res.ok) throw new Error('Gagal mengambil data pesanan.');
      const order = await res.json();
      SharedHistoryModal.close();
      const w = window as unknown as { openReceiptModal?: (o: unknown) => void };
      if (typeof w.openReceiptModal === 'function') {
        w.openReceiptModal(order);
      }
    } catch (err) {
      alert('Gagal membuka struk: ' + (err instanceof Error ? err.message : String(err)));
    }
  }

  static goToTrack(orderId: string, email: string): void {
    const isHelpPage = document.body.dataset.page === 'bantuan';
    if (isHelpPage) {
      SharedHistoryModal.close();
      const orderInput = document.getElementById('track-order') as HTMLInputElement | null;
      const emailInput = document.getElementById('track-email') as HTMLInputElement | null;
      const trackForm = document.querySelector<HTMLFormElement>('[data-track-form]');
      const section = document.getElementById('lacak-pesanan');
      if (orderInput) orderInput.value = orderId;
      if (emailInput) emailInput.value = email;
      section?.scrollIntoView({ behavior: 'smooth', block: 'start' });
      trackForm?.requestSubmit();
      return;
    }
    window.location.href = `bantuan.html?order=${encodeURIComponent(orderId)}&email=${encodeURIComponent(email)}#lacak-pesanan`;
  }

  static goToReview(): void {
    const isHelpPage = document.body.dataset.page === 'bantuan';
    if (isHelpPage) {
      SharedHistoryModal.close();
      document.getElementById('penilaian')?.scrollIntoView({ behavior: 'smooth', block: 'start' });
      return;
    }
    window.location.href = 'bantuan.html#penilaian';
  }

  static async resumePayment(orderId: string): Promise<void> {
    const midtrans = window.meowMidtrans;
    if (!midtrans) return;
    try {
      const cfg = await midtrans.getConfig();
      if (!cfg.enabled) {
        alert('Midtrans belum dikonfigurasi.');
        return;
      }
      await midtrans.payOrder({ id: orderId }, cfg, {
        onBeforeOpen: () => SharedHistoryModal.close(),
        onPaid: (paidOrder) => {
          const w = window as unknown as { openReceiptModal?: (o: unknown) => void };
          w.openReceiptModal?.(paidOrder);
        },
        onPendingOrClose: (msg) => alert(msg),
        onError: (msg) => alert(msg),
      });
    } catch (err) {
      alert(err instanceof Error ? err.message : String(err));
    }
  }
}
