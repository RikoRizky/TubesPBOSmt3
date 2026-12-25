import { config } from '../config';

export interface MidtransConfig {
  enabled: boolean;
  isProduction: boolean;
  clientKey: string;
  snapJsUrl: string;
}

declare global {
  interface Window {
    meowMidtrans?: typeof MidtransCheckout;
  }
}

export class MidtransCheckout {
  private static pollTimer: number | null = null;
  private static activeOrderId: string | null = null;
  private static activePaidHandler: ((updatedOrder: unknown) => void) | null = null;

  static mount(): void {
    window.meowMidtrans = MidtransCheckout;
    if (!document.getElementById('midtrans-modal')) {
      document.body.insertAdjacentHTML('beforeend', MidtransCheckout.modalHTML());
    }
    void MidtransCheckout.handleReturnFromMidtrans();
  }

  private static modalHTML(): string {
    return `
      <div id="midtrans-modal" class="custom-modal-backdrop" style="display:none; z-index: 100000;">
        <div class="custom-modal-card" style="max-width: 520px; width: 96%; max-height: 92vh; padding: 0; overflow: hidden; display: flex; flex-direction: column;">
          <div class="modal-header" style="padding: 0.85rem 1.25rem; flex-shrink: 0;">
            <div>
              <h3 id="midtrans-modal-title" style="font-size:1.05rem; font-weight:700; margin:0;">💳 Pembayaran Midtrans</h3>
              <span id="midtrans-modal-sub" style="font-size:0.78rem; color:#6B7280;">Selesaikan pembayaran di bawah ini</span>
            </div>
            <button type="button" class="modal-close-btn" onclick="window.meowMidtrans?.closeModal()" aria-label="Tutup">✕</button>
          </div>
          <div style="background:#FDFBF7; position:relative; flex: 1; min-height: 0; overflow: hidden;">
            <iframe id="midtrans-iframe" title="Pembayaran Midtrans" style="width:100%; height:min(480px, 64vh); border:none; display:block; background:#FFF;"></iframe>
          </div>
          <div style="display:flex; justify-content:space-between; align-items:center; gap:8px; padding:0.75rem 1.25rem; border-top:1px solid #E5E7EB; background:#FFF; flex-wrap:wrap; flex-shrink: 0;">
            <span id="midtrans-poll-status" style="font-size:0.78rem; color:#6B7280;">Menunggu konfirmasi pembayaran…</span>
            <div style="display:flex; gap:8px;">
              <button type="button" class="btn btn-outline btn-sm" onclick="window.meowMidtrans?.closeModal()">Bayar Nanti</button>
              <button type="button" id="midtrans-check-btn" class="btn btn-primary btn-sm" onclick="window.meowMidtrans?.checkNow()">Cek Status Bayar</button>
            </div>
          </div>
        </div>
      </div>
    `;
  }

  static async getConfig(): Promise<MidtransConfig> {
    try {
      const res = await fetch(`${config.apiBaseUrl}/orders/midtrans-config`);
      if (!res.ok) return { enabled: false, isProduction: false, clientKey: '', snapJsUrl: '' };
      return (await res.json()) as MidtransConfig;
    } catch {
      return { enabled: false, isProduction: false, clientKey: '', snapJsUrl: '' };
    }
  }

  static async payOrder(
    order: { id: string },
    _cfg: MidtransConfig,
    handlers: {
      onBeforeOpen?: () => void;
      onPaid: (updatedOrder: unknown) => void;
      onPendingOrClose: (message: string) => void;
      onError: (message: string) => void;
    },
  ): Promise<void> {
    const finishUrl = `${window.location.origin}/index.html`;
    const tokenRes = await fetch(
      `${config.apiBaseUrl}/orders/${encodeURIComponent(order.id)}/snap-token?finishUrl=${encodeURIComponent(finishUrl)}`,
      { method: 'POST' },
    );
    const tokenData = (await tokenRes.json().catch(() => null)) as {
      token?: string;
      redirectUrl?: string;
      message?: string;
    } | null;

    if (!tokenRes.ok || !tokenData?.redirectUrl) {
      throw new Error(tokenData?.message || 'Gagal membuat halaman pembayaran Midtrans.');
    }

    handlers.onBeforeOpen?.();
    MidtransCheckout.openModal(order.id, tokenData.redirectUrl, handlers.onPaid);
  }

  static openModal(orderId: string, redirectUrl: string, onPaid: (updatedOrder: unknown) => void): void {
    MidtransCheckout.stopPolling();
    MidtransCheckout.activeOrderId = orderId;
    MidtransCheckout.activePaidHandler = onPaid;

    const modal = document.getElementById('midtrans-modal');
    const iframe = document.getElementById('midtrans-iframe') as HTMLIFrameElement | null;
    const title = document.getElementById('midtrans-modal-title');
    const statusText = document.getElementById('midtrans-poll-status');

    if (title) title.textContent = `💳 Pembayaran Midtrans — ${orderId}`;
    if (statusText) statusText.textContent = 'Menunggu konfirmasi pembayaran…';
    if (iframe) iframe.src = redirectUrl;
    if (modal) modal.style.display = 'flex';

    MidtransCheckout.pollTimer = window.setInterval(() => {
      void MidtransCheckout.checkNow(true);
    }, 3000);
  }

  static closeModal(): void {
    MidtransCheckout.stopPolling();
    const modal = document.getElementById('midtrans-modal');
    const iframe = document.getElementById('midtrans-iframe') as HTMLIFrameElement | null;
    if (iframe) iframe.src = 'about:blank';
    if (modal) modal.style.display = 'none';
    MidtransCheckout.activeOrderId = null;
    MidtransCheckout.activePaidHandler = null;
  }

  static async checkNow(silent = false): Promise<void> {
    const orderId = MidtransCheckout.activeOrderId;
    if (!orderId) return;

    const statusText = document.getElementById('midtrans-poll-status');
    const btn = document.getElementById('midtrans-check-btn') as HTMLButtonElement | null;
    if (!silent && btn) {
      btn.disabled = true;
      btn.textContent = 'Mengecek…';
    }

    try {
      const res = await fetch(`${config.apiBaseUrl}/orders/${encodeURIComponent(orderId)}/payment-status`);
      if (!res.ok) return;
      const data = (await res.json()) as { paid?: boolean; midtransStatus?: string; order?: unknown };

      if (data.paid && data.order) {
        const handler = MidtransCheckout.activePaidHandler;
        MidtransCheckout.closeModal();
        const w = window as unknown as {
          saveOrderToLocalStorage?: (o: unknown) => void;
          openReceiptModal?: (o: unknown) => void;
        };
        w.saveOrderToLocalStorage?.(data.order);
        if (handler) {
          handler(data.order);
        } else {
          w.openReceiptModal?.(data.order);
        }
        return;
      }

      if (!silent && statusText) {
        statusText.textContent = data.midtransStatus
          ? `Status Midtrans: ${data.midtransStatus} (belum lunas)`
          : 'Pembayaran belum selesai. Silakan selesaikan di atas atau klik Bayar Nanti.';
      }
    } finally {
      if (!silent && btn) {
        btn.disabled = false;
        btn.textContent = 'Cek Status Bayar';
      }
    }
  }

  private static stopPolling(): void {
    if (MidtransCheckout.pollTimer !== null) {
      window.clearInterval(MidtransCheckout.pollTimer);
      MidtransCheckout.pollTimer = null;
    }
  }

  private static async handleReturnFromMidtrans(): Promise<void> {
    const params = new URLSearchParams(window.location.search);
    const orderId = params.get('order_id');
    const txStatus = (params.get('transaction_status') || '').toLowerCase();

    if (!orderId || !txStatus) return;

    window.history.replaceState(null, '', window.location.pathname);

    if (txStatus === 'settlement' || txStatus === 'capture') {
      try {
        const res = await fetch(`${config.apiBaseUrl}/orders/${encodeURIComponent(orderId)}/confirm-payment`, {
          method: 'POST',
        });
        if (res.ok) {
          const updatedOrder = await res.json();
          const w = window as unknown as {
            saveOrderToLocalStorage?: (o: unknown) => void;
            openReceiptModal?: (o: unknown) => void;
          };
          w.saveOrderToLocalStorage?.(updatedOrder);
          w.openReceiptModal?.(updatedOrder);
        }
      } catch {
        // abaikan jika gagal
      }
    } else if (txStatus === 'pending') {
      const w = window as unknown as { openHistoryModal?: () => void };
      w.openHistoryModal?.();
    }
  }
}
