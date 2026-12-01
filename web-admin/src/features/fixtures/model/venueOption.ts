// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// A venue offered in a picker. Built from the venues list, venue details or fixture details alike.
export interface VenueOption {
  id: string
  name: string
  city: string | null
}

export const getVenueOptionLabel = ({ name, city }: VenueOption): string => (city ? `${name}, ${city}` : name)

// The selected venue is usually not among the searched options; it is added to them, so the picker can show it as
// selected.
export const withSelectedVenue = (options: VenueOption[], selected: VenueOption | null): VenueOption[] =>
  selected && !options.some((option) => option.id === selected.id) ? [selected, ...options] : options
