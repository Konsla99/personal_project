export function shouldAutoImportLocalSources(hostname: string, port: string): boolean {
  return (hostname === 'localhost' || hostname === '127.0.0.1') && port === '4173';
}
