import { useLocale } from '@/hooks/useLocale';
import { useOverview } from '@/hooks/useOverview';

export function Home() {
  const { locale, t } = useLocale();
  const overview = useOverview();

  return (
    <div className="p-8">
      <h1 className="text-2xl font-semibold mb-4">{t.home.title}</h1>
      <p className="text-muted-foreground">{t.home.intro}</p>

      <section aria-labelledby="service-status" className="mt-8 max-w-xl">
        <h2 id="service-status" className="text-lg font-semibold mb-2">
          {t.home.serviceStatus}
        </h2>

        {overview.status === 'loading' && <p role="status">{t.home.loading}</p>}

        {/* 403: signed in, but without Overview-Read. The server decided; the page only says so. */}
        {overview.status === 'error' && (
          <p role="alert">{overview.httpStatus === 403 ? t.home.forbidden : t.home.loadError}</p>
        )}

        {overview.status === 'success' && (
          <dl className="grid grid-cols-[max-content_1fr] gap-x-6 gap-y-2">
            <dt className="font-medium">{t.home.serviceName}</dt>
            <dd>{overview.data.serviceName}</dd>
            <dt className="font-medium">{t.home.environment}</dt>
            <dd>{overview.data.environmentName}</dd>
            <dt className="font-medium">{t.home.serverTime}</dt>
            <dd>
              <time dateTime={overview.data.serverTimeUtc}>
                {new Date(overview.data.serverTimeUtc).toLocaleString(locale)}
              </time>
            </dd>
          </dl>
        )}
      </section>
    </div>
  );
}
