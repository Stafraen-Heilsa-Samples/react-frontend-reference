import { Outlet, useLocation, Link } from 'react-router';
import { LayoutDashboard, Globe } from 'lucide-react';

interface NavItem {
  path: string;
  label: string;
  icon: typeof LayoutDashboard;
}

const navigationItems: NavItem[] = [
  { path: '/', label: 'Yfirlit', icon: LayoutDashboard },
];

export function Layout() {
  const location = useLocation();

  function isActive(path: string): boolean {
    if (path === '/') {
      return location.pathname === '/';
    }
    return location.pathname.startsWith(path);
  }

  return (
    <div className="flex h-screen bg-[#f2f5fd] font-['IBM_Plex_Sans',sans-serif]">
      {/* Left Sidebar */}
      <aside className="w-64 bg-[#202c53] text-white flex flex-col">
        {/* Logo/Brand */}
        <div className="p-6 border-b border-[#3d4e7a]">
          <h1 className="text-xl font-semibold">TEMPLATE</h1>
          <p className="text-sm text-[#b2c7ed] mt-1">Stjornbord</p>
        </div>

        {/* Navigation */}
        <nav className="flex-1 py-4">
          {navigationItems.map((item) => {
            const Icon = item.icon;
            const active = isActive(item.path);

            return (
              <Link
                key={item.path}
                to={item.path}
                className={`flex items-center gap-3 px-6 py-3 transition-colors ${
                  active
                    ? 'bg-[#0061ff] text-white'
                    : 'text-[#b2c7ed] hover:bg-[#2e3a5c] hover:text-white'
                }`}
              >
                <Icon size={20} />
                <span className="font-medium">{item.label}</span>
              </Link>
            );
          })}
        </nav>

        {/* Bottom Section */}
        <div className="border-t border-[#3d4e7a]">
          <div className="px-6 py-3 text-sm text-[#b2c7ed] space-y-2">
            <div className="flex items-center gap-2">
              <Globe size={16} />
              <span>Islenska</span>
            </div>
          </div>
        </div>
      </aside>

      {/* Main Content */}
      <main className="flex-1 overflow-auto">
        <Outlet />
      </main>
    </div>
  );
}
