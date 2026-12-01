/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Base URL of the .NET backend API. Empty means same origin (the hosting ASP.NET service). */
  readonly VITE_API_BASE_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
