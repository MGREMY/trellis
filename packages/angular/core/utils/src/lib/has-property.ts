/**
 * Tells whether `value` is an object holding the property `key`.
 *
 * @param value - Value to check
 * @param key - Property name
 * @returns `true` when `value` is an object with that property, narrowing it to `Record<K, unknown>`
 */
export function hasProperty<K extends PropertyKey>(
  value: unknown,
  key: K
): value is Record<K, unknown> {
  return typeof value === 'object' && value !== null && value !== undefined && key in value;
}
