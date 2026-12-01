// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Checkbox, MenuItem, TextField } from '@mui/material'

interface MultiSelectFilterProps<T extends string> {
  label: string
  options: readonly T[]
  value: T[] | undefined
  getOptionLabel: (option: T) => string
  // Called with undefined once nothing is selected, so the filter is dropped.
  onChange: (value: T[] | undefined) => void
  minWidth?: number
}

// A filter bar select of several values (e.g. statuses), each option with a checkbox.
export const MultiSelectFilter = <T extends string>({
  label,
  options,
  value,
  getOptionLabel,
  onChange,
  minWidth = 150,
}: MultiSelectFilterProps<T>) => (
  <TextField
    select
    size="small"
    label={label}
    value={value ?? []}
    onChange={(event) => {
      // A multiple select reports an array of the chosen values.
      const selected = event.target.value as unknown as T[]
      onChange(selected.length > 0 ? selected : undefined)
    }}
    sx={{ minWidth }}
    slotProps={{
      select: {
        multiple: true,
        renderValue: (selected) => (selected as T[]).map(getOptionLabel).join(', '),
      },
    }}
  >
    {options.map((option) => (
      <MenuItem key={option} value={option}>
        <Checkbox size="small" checked={value?.includes(option) ?? false} sx={{ p: 0.5, mr: 1 }} />
        {getOptionLabel(option)}
      </MenuItem>
    ))}
  </TextField>
)
