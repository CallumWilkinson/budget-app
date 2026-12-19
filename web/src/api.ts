export interface AppInfo {
  name: string;
  currency: string;
}

export async function fetchAppInfo(): Promise<AppInfo> {
  const response = await fetch('/api/info');

  if (!response.ok) {
    throw new Error(`API responded with ${String(response.status)}`);
  }

  return (await response.json()) as AppInfo;
}
