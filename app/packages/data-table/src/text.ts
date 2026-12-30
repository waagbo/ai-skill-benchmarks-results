// The one rule for comparing text. The demo server has the same rule in C# (TextRule.cs),
// and tests/shared/query-cases.json holds both to it. No locale-aware comparison.

/**
 * Lower-cased text, for search and filters. Each letter lower-cases on its own, without the
 * special cases of `toLowerCase` for Σ and İ, so that C# gives the same result.
 */
export function lower(text: string): string {
  return text.replace(/İ/g, 'i').replace(/Σ/g, 'σ').toLowerCase();
}

/** The key that text sorts by, compared by character code: no case, no accents, ø as o. */
export function sortKey(text: string): string {
  return lower(text).normalize('NFD').replace(/\p{M}/gu, '').replace(/ø/g, 'o');
}
