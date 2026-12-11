// Lists like "expense categories" are DATA (admin → Settings), so pages load them from the API.
// Names are stored as one word ("FullTime", "IdDocument"); this turns them into "Full Time", "Id Document" for display.
export function humanize(name: string | null | undefined): string {
  return (name ?? '').replace(/([a-z])([A-Z])/g, '$1 $2');
}
