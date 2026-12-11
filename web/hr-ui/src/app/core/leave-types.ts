// Leave types are DATA (an admin adds them in Settings), so their colors can't be hard-coded per name.
// A type gets the categorical color of its POSITION in the list (fixed order, validated for color-blind readers):
// the same type always keeps the same color, and a new type simply takes the next one.
export const SERIES_COLORS = 8;

export function seriesColor(index: number): string {
  return index >= 0 && index < SERIES_COLORS ? `var(--series-${index + 1})` : 'var(--text-3)'; // beyond 8: neutral gray
}
