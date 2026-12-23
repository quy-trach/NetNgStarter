/**
 * Utility functions for reading currency numbers into words (Vietnamese & English).
 * Supports standard enterprise banking format preview.
 */

const DIGITS_VI = ['không', 'một', 'hai', 'ba', 'bốn', 'năm', 'sáu', 'bảy', 'tám', 'chín'];
const SCALES_VI = ['', 'nghìn', 'triệu', 'tỷ', 'nghìn tỷ', 'triệu tỷ'];

const ONES_EN = ['', 'one', 'two', 'three', 'four', 'five', 'six', 'seven', 'eight', 'nine'];
const TEENS_EN = [
  'ten',
  'eleven',
  'twelve',
  'thirteen',
  'fourteen',
  'fifteen',
  'sixteen',
  'seventeen',
  'eighteen',
  'nineteen',
];
const TENS_EN = ['', '', 'twenty', 'thirty', 'forty', 'fifty', 'sixty', 'seventy', 'eighty', 'ninety'];
const SCALES_EN = ['', 'thousand', 'million', 'billion', 'trillion'];

function readTripleVi(triple: number, hasHigherGroup: boolean): string {
  const h = Math.floor(triple / 100);
  const t = Math.floor((triple % 100) / 10);
  const u = triple % 10;
  const res: string[] = [];

  if (h > 0 || hasHigherGroup) {
    res.push(DIGITS_VI[h] + ' trăm');
  }

  if (t > 1) {
    res.push(DIGITS_VI[t] + ' mươi');
    if (u === 1) res.push('mốt');
    else if (u === 5) res.push('lăm');
    else if (u > 0) res.push(DIGITS_VI[u]);
  } else if (t === 1) {
    res.push('mười');
    if (u === 5) res.push('lăm');
    else if (u > 0) res.push(DIGITS_VI[u]);
  } else {
    // t === 0
    if ((h > 0 || hasHigherGroup) && u > 0) {
      res.push('linh ' + DIGITS_VI[u]);
    } else if (u > 0) {
      res.push(DIGITS_VI[u]);
    }
  }

  return res.join(' ');
}

export function convertVndToWords(amount: number): string {
  if (amount === 0) return 'Không đồng';
  if (!amount || amount < 0 || isNaN(amount)) return '';

  const floored = Math.floor(amount);
  const groups: number[] = [];
  let temp = floored;

  while (temp > 0) {
    groups.push(temp % 1000);
    temp = Math.floor(temp / 1000);
  }

  const words: string[] = [];
  for (let i = groups.length - 1; i >= 0; i--) {
    const grp = groups[i];
    if (grp > 0) {
      const hasHigher = i < groups.length - 1;
      const grpWords = readTripleVi(grp, hasHigher);
      const scale = SCALES_VI[i] ? ' ' + SCALES_VI[i] : '';
      words.push(grpWords + scale);
    }
  }

  const str = words.join(' ').trim().replace(/\s+/g, ' ');
  if (!str) return '';
  return str.charAt(0).toUpperCase() + str.slice(1) + ' đồng';
}

function readTripleEn(triple: number): string {
  const h = Math.floor(triple / 100);
  const t = Math.floor((triple % 100) / 10);
  const u = triple % 10;
  const res: string[] = [];

  if (h > 0) {
    res.push(ONES_EN[h] + ' hundred');
  }

  if (t === 1) {
    res.push(TEENS_EN[u]);
  } else if (t > 1) {
    if (u > 0) {
      res.push(TENS_EN[t] + '-' + ONES_EN[u]);
    } else {
      res.push(TENS_EN[t]);
    }
  } else if (u > 0) {
    res.push(ONES_EN[u]);
  }

  return res.join(' ');
}

export function convertEnglishCurrencyToWords(amount: number, currency = 'VND'): string {
  if (amount === 0) return `Zero ${currency}`;
  if (!amount || amount < 0 || isNaN(amount)) return '';

  const floored = Math.floor(amount);
  const groups: number[] = [];
  let temp = floored;

  while (temp > 0) {
    groups.push(temp % 1000);
    temp = Math.floor(temp / 1000);
  }

  const words: string[] = [];
  for (let i = groups.length - 1; i >= 0; i--) {
    const grp = groups[i];
    if (grp > 0) {
      const grpWords = readTripleEn(grp);
      const scale = SCALES_EN[i] ? ' ' + SCALES_EN[i] : '';
      words.push(grpWords + scale);
    }
  }

  const str = words.join(' ').trim().replace(/\s+/g, ' ');
  if (!str) return '';
  return str.charAt(0).toUpperCase() + str.slice(1) + ' ' + currency;
}

export function convertCurrencyToWords(
  amount: number | null | undefined,
  lang = 'vi',
  currency = 'VND',
): string {
  if (amount === null || amount === undefined || isNaN(amount)) {
    return '';
  }
  const isEn = lang.toLowerCase().startsWith('en');
  return isEn ? convertEnglishCurrencyToWords(amount, currency) : convertVndToWords(amount);
}
