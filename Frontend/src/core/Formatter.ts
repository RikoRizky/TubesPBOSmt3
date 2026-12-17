/**
 * Kelas utilitas statis untuk format angka & tanggal gaya Indonesia.
 * Constructor dibuat private: kelas ini tidak untuk dibuat objeknya.
 */
export class Formatter {
  private static readonly rupiahFormat = new Intl.NumberFormat('id-ID', {
    style: 'currency',
    currency: 'IDR',
    maximumFractionDigits: 0,
  });

  private static readonly dateTimeFormat = new Intl.DateTimeFormat('id-ID', {
    day: 'numeric',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  });

  private constructor() {}

  /** 145000 -> "Rp145.000" */
  static rupiah(amount: number): string {
    return Formatter.rupiahFormat.format(amount).replace(/\s/g, '');
  }

  /** 1240 -> "1,2rb" */
  static compact(value: number): string {
    if (value < 1000) return String(value);
    return `${(value / 1000).toFixed(1).replace('.', ',').replace(',0', '')}rb`;
  }

  /** 4.9 -> "4,9" */
  static decimal(value: number, digits = 0): string {
    return value.toLocaleString('id-ID', { minimumFractionDigits: digits, maximumFractionDigits: digits });
  }

  /** ISO -> "4 Nov, 19.02" (tahan terhadap pemisah waktu titik dari locale id-ID) */
  static dateTime(iso: string): string {
    const normalized = String(iso).replace(/T(\d{2})\.(\d{2})\.(\d{2})/, 'T$1:$2:$3');
    const date = new Date(normalized);
    if (Number.isNaN(date.getTime())) return iso;
    return Formatter.dateTimeFormat.format(date).replace(' pukul', ',');
  }
}
