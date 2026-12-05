import { resolve } from 'node:path';
import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig(({ mode, command }) => {
  const env = loadEnv(mode, process.cwd(), '');
  const proxyTarget = env.VITE_CORE_API_PROXY_TARGET?.trim() || 'http://localhost:5243';
  const frontNodeModules = resolve(__dirname, 'node_modules');

  return {
    // Relative at build time so the server-injected <base href> drives the deployed prefix; root during dev.
    base: command === 'build' ? './' : '/',
    plugins: [react()],
    resolve: {
      alias: {
        '@manoir-app/core-admin-ui-kit/app-brand-header': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/AppBrandHeader.tsx'),
        '@manoir-app/core-admin-ui-kit/auth-session-store': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/stores/authSessionStore.ts'),
        '@manoir-app/core-admin-ui-kit/default-admin-shell': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/DefaultAdminShell.tsx'),
        '@manoir-app/core-admin-ui-kit/dialog': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/Dialog.tsx'),
        '@manoir-app/core-admin-ui-kit/inline-tabs': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/InlineTabs.tsx'),
        '@manoir-app/core-admin-ui-kit/login-page': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/LoginPage.tsx'),
        '@manoir-app/core-admin-ui-kit/shell-header': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/ShellHeader.tsx'),
        '@manoir-app/core-admin-ui-kit/domain-navigation': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/DomainNavigation.tsx'),
        '@manoir-app/core-admin-ui-kit/sidebar-nav': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/SidebarNav.tsx'),
        '@manoir-app/core-admin-ui-kit/button': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/Button.tsx'),
        '@manoir-app/core-admin-ui-kit/card': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/Card.tsx'),
        '@manoir-app/core-admin-ui-kit/list-row': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/ListRow.tsx'),
        '@manoir-app/core-admin-ui-kit/page-header': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/PageHeader.tsx'),
        '@manoir-app/core-admin-ui-kit/status-pill': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/StatusPill.tsx'),
        '@manoir-app/core-admin-ui-kit/empty-state': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/EmptyState.tsx'),
        '@manoir-app/core-admin-ui-kit/stat-card': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/StatCard.tsx'),
        '@manoir-app/core-admin-ui-kit/data-table': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/DataTable.tsx'),
        '@manoir-app/core-admin-ui-kit/text-field': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/TextField.tsx'),
        '@manoir-app/core-admin-ui-kit/search-input': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/SearchInput.tsx'),
        '@manoir-app/core-admin-ui-kit/section-title': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/SectionTitle.tsx'),
        '@manoir-app/core-admin-ui-kit/toggle-switch': resolve(__dirname, '../MaNoir.Core.AdminUi.Kit/src/components/ToggleSwitch.tsx'),
        react: resolve(frontNodeModules, 'react'),
        'react-dom': resolve(frontNodeModules, 'react-dom'),
        'react/jsx-dev-runtime': resolve(frontNodeModules, 'react/jsx-dev-runtime.js'),
        'react/jsx-runtime': resolve(frontNodeModules, 'react/jsx-runtime.js'),
      },
      dedupe: ['react', 'react-dom'],
    },
    server: {
      port: 5175,
      fs: {
        // The Kit sources and its bundled fonts live next to this app.
        allow: [resolve(__dirname, '..')],
      },
      proxy: {
        '/api/core': {
          target: proxyTarget,
          changeOrigin: true,
          secure: false,
        },
      },
    },
  };
});