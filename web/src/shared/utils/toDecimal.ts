// The API serializes decimals (e.g. coordinates) as `number | string`; a missing or invalid value is null.
export const toDecimal = (value: number | string | null | undefined): number | null => {
  if (value === null || value === undefined || value === '') {
    return null
  }

  const number = Number(value)
  return Number.isFinite(number) ? number : null
}
