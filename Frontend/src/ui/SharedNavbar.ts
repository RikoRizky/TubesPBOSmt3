/**
 * Sumber tunggal (single source of truth) untuk Navbar di seluruh halaman MeowPlace.
 * Mengubah isi navbar cukup di file ini — index.html dan bantuan.html otomatis mengikuti.
 */
export class SharedNavbar {
  static mount(): void {
    const header = document.querySelector<HTMLElement>('[data-header]');
    if (!header) return;

    const isHelpPage = document.body.dataset.page === 'bantuan';
    const prefix = isHelpPage ? 'index.html' : '';
    const chatHref = isHelpPage ? '#hubungi' : '#kontak';

    header.innerHTML = `
      <div class="container header-inner">
        <a href="${prefix}#beranda" class="logo" aria-label="MeowPlace, kembali ke beranda">
          <svg class="logo-mark" viewBox="0 0 40 40" aria-hidden="true">
            <path d="M8 15 6.5 4.5l8.5 6h10l8.5-6L32 15c1.6 2.2 2.5 4.6 2.5 7.2C34.5 30 28 35 20 35S5.5 30 5.5 22.2C5.5 19.6 6.4 17.2 8 15Z" fill="#F97316" />
            <path d="M9.6 12.6 9 8.6l3.6 2.6ZM30.4 12.6l.6-4-3.6 2.6Z" fill="#FED7AA" />
            <circle cx="14.5" cy="22" r="2.2" fill="#2B1B12" />
            <circle cx="25.5" cy="22" r="2.2" fill="#2B1B12" />
            <path d="M18.2 26.4h3.6L20 28.5Z" fill="#2B1B12" />
          </svg>
          <span class="logo-text">Meow<span>Place</span></span>
        </a>

        <nav class="navbar" id="navbar" data-navbar aria-label="Navigasi utama">
          <div class="navbar-top">
            <span class="logo-text">Meow<span>Place</span></span>
            <button class="icon-btn" type="button" data-nav-close aria-label="Tutup menu">
              <svg class="icon"><use href="#i-close" /></svg>
            </button>
          </div>

          <ul class="navbar-list" data-nav-list>
            <li><a href="${prefix}#beranda" class="navbar-link" data-nav-link>Beranda</a></li>
            <li><a href="${prefix}#kategori" class="navbar-link" data-nav-link>Kategori</a></li>
            <li><a href="${prefix}#promo" class="navbar-link" data-nav-link>Promo</a></li>
            <li><a href="${prefix}#belanja" class="navbar-link" data-nav-link>Belanja</a></li>
            <li><a href="${prefix}#testimoni" class="navbar-link" data-nav-link>Testimoni</a></li>
            <li><a href="bantuan.html" class="navbar-link${isHelpPage ? ' is-active' : ''}"${isHelpPage ? ' aria-current="page"' : ''}>Bantuan &amp; Lacak</a></li>
            <li class="nav-indicator" data-nav-indicator aria-hidden="true"></li>
          </ul>

          <div class="navbar-bottom">
            <p>Butuh bantuan memilih?</p>
            <a href="${chatHref}" class="navbar-contact" data-nav-link>
              <svg class="icon"><use href="#i-chat" /></svg> Chat dokter hewan
            </a>
          </div>
        </nav>

        <div class="header-actions">
          <button class="icon-btn" type="button" data-search-open aria-label="Cari produk" aria-keyshortcuts="/">
            <svg class="icon"><use href="#i-search" /></svg>
          </button>
          <button class="icon-btn" type="button" data-wish-open aria-label="Lihat favorit">
            <svg class="icon"><use href="#i-heart" /></svg>
            <span class="count-badge" data-wish-count hidden>0</span>
          </button>
          <button class="icon-btn" type="button" data-cart-open aria-label="Buka keranjang" aria-controls="keranjang">
            <svg class="icon"><use href="#i-bag" /></svg>
            <span class="count-badge" data-cart-count hidden>0</span>
          </button>
          <button class="icon-btn" type="button" onclick="openHistoryModal()" aria-label="Riwayat pesanan" title="Riwayat Pesanan">
            <svg class="icon"><use href="#i-receipt" /></svg>
          </button>
          <button class="icon-btn nav-toggle" type="button" data-nav-open aria-label="Buka menu" aria-controls="navbar" aria-expanded="false">
            <svg class="icon"><use href="#i-menu" /></svg>
          </button>
        </div>
      </div>
    `;
  }
}
