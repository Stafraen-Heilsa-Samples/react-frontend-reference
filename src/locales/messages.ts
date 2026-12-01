import { en } from './en';
import { is, type Messages } from './is';

/** Supported UI languages. Icelandic and English are the minimum (Þróunarhandbók 6. útg., kafli 10.3). */
export const messages: Record<Locale, Messages> = { is, en };

export type Locale = 'is' | 'en';

export const defaultLocale: Locale = 'is';

export type { Messages };
