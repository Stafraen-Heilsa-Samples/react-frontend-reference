import { Globe, LayoutDashboard, LogOut } from 'lucide-react';
import { Link, Outlet, useLocation, useSearchParams } from 'react-router';

import { AUTH_FAILED_PARAM } from '@/api/authRecovery';
import { SIGN_OUT_URL } from '@/api/Session';
import { AuthFailedNotice } from '@/components/Sameiginlegt/AuthFailedNotice';
import { useLocale } from '@/hooks/useLocale';
import { useSession } from '@/hooks/useSession';
import type { Messages } from '@/locales/messages';

interface NavItem {
  path: string;
  labelKey: keyof Messages['nav'];
  icon: typeof LayoutDashboard;
}

const navigationItems: NavItem[] = [{ path: '/', labelKey: 'home', icon: LayoutDashboard }];

export function Layout() {
  const location = useLocation();
  const [searchParams] = useSearchParams();
  const { locale, t, setLocale } = useLocale();

  // After a failed sign-in recovery, show the notice and make no API calls: another 401 would only
  // start the recovery again.
  const authFailed = searchParams.get(AUTH_FAILED_PARAM) === '1';
  const session = useSession(!authFailed);

  function isActive(path: string): boolean {
    if (path === '/') {
      return location.pathname === '/';
    }
    return location.pathname.startsWith(path);
  }

  function handleLanguageToggle() {
    setLocale(locale === 'is' ? 'en' : 'is');
  }

  return (
    <div className="flex h-screen bg-[#f2f5fd] font-['IBM_Plex_Sans',sans-serif]">
      {/* Left Sidebar */}
      <aside className="w-64 bg-[#202c53] text-white flex flex-col">
        {/* Logo/Brand */}
        <div className="p-6 border-b border-[#3d4e7a]">
          <p className="text-xl font-semibold">{t.layout.appName}</p>
          <p className="text-sm text-[#b2c7ed] mt-1">{t.layout.subtitle}</p>
        </div>

        {/* Navigation */}
        <nav aria-label={t.layout.mainNavigation} className="flex-1 py-4">
          {navigationItems.map((item) => {
            const Icon = item.icon;
            const active = isActive(item.path);

            return (
              <Link
                key={item.path}
                to={item.path}
                aria-current={active ? 'page' : undefined}
                className={`flex items-center gap-3 px-6 py-3 transition-colors ${
                  active
                    ? 'bg-[#0061ff] text-white'
                    : 'text-[#b2c7ed] hover:bg-[#2e3a5c] hover:text-white'
                }`}
              >
                <Icon size={20} aria-hidden="true" />
                <span className="font-medium">{t.nav[item.labelKey]}</span>
              </Link>
            );
          })}
        </nav>

        {/* Bottom Section */}
        <div className="border-t border-[#3d4e7a]">
          <div className="px-6 py-3 text-sm text-[#b2c7ed] space-y-2">
            {session.status === 'success' && (
              <>
                <p>
                  <span className="sr-only">{t.layout.signedInAs}: </span>
                  <span className="text-white">{session.data.name}</span>
                </p>
                {/* A full navigation: sign-out is a redirect chain through the identity provider */}
                <a href={SIGN_OUT_URL} className="flex items-center gap-2 hover:text-white">
                  <LogOut size={16} aria-hidden="true" />
                  <span>{t.layout.signOut}</span>
                </a>
              </>
            )}
            <button
              type="button"
              onClick={handleLanguageToggle}
              aria-label={t.layout.languageSwitch}
              className="flex items-center gap-2 hover:text-white"
            >
              <Globe size={16} aria-hidden="true" />
              <span>{t.layout.currentLanguage}</span>
            </button>
          </div>
        </div>
      </aside>

      {/* Main Content */}
      <main className="flex-1 overflow-auto">{authFailed ? <AuthFailedNotice /> : <Outlet />}</main>
    </div>
  );
}
