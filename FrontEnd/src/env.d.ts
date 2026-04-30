/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_RIDER_API: string;
  readonly VITE_DRIVER_API: string;
  readonly VITE_TRIP_API: string;
  readonly VITE_LOCATION_API: string;
  readonly VITE_NOTIFICATION_API: string;
  readonly VITE_ANALYTICS_API: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}
