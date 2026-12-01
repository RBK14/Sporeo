// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement } from 'react'
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined'
import EditIcon from '@mui/icons-material/Edit'
import EditLocationAltOutlinedIcon from '@mui/icons-material/EditLocationAltOutlined'
import LockOpenIcon from '@mui/icons-material/LockOpen'
import TravelExploreOutlinedIcon from '@mui/icons-material/TravelExploreOutlined'

import { type VenueDialogKind } from '../model/venues.types'

interface VenueActionAppearance {
  icon: ReactElement
  color?: 'warning' | 'error'
}

// How each venue action looks – shared by the table rows and the hero of the details page.
export const venueActionAppearance: Record<VenueDialogKind, VenueActionAppearance> = {
  edit: { icon: <EditIcon fontSize="small" /> },
  location: { icon: <EditLocationAltOutlinedIcon fontSize="small" /> },
  retryGeocoding: { icon: <TravelExploreOutlinedIcon fontSize="small" /> },
  unlock: { icon: <LockOpenIcon fontSize="small" />, color: 'warning' },
  delete: { icon: <DeleteOutlinedIcon fontSize="small" />, color: 'error' },
}

// Order of the actions in a table row and in the hero.
export const venueActionKinds: readonly VenueDialogKind[] = ['edit', 'location', 'retryGeocoding', 'unlock', 'delete']
