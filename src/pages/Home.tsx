import { useLocale } from '@/hooks/useLocale';

export function Home() {
  const { t } = useLocale();

  return (
    <div className="p-8">
      <h1 className="text-2xl font-semibold mb-4">{t.home.title}</h1>
      <p className="text-muted-foreground">{t.home.intro}</p>
    </div>
  );
}
