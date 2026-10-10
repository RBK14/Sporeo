// A venue offered in a picker. Built from the venues list, venue details or fixture details alike.
export interface VenueOption {
  id: string
  name: string
  city: string | null
}

export const getVenueOptionLabel = ({ name, city }: VenueOption): string => (city ? `${name}, ${city}` : name)
