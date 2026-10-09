// The API serializes 64-bit counts as `number | string`.
export const toCount = (value: number | string): number => {
  const count = Number(value)

  return Number.isFinite(count) ? count : 0
}
