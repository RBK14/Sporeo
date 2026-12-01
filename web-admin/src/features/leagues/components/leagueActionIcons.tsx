// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement } from 'react'
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined'
import EditIcon from '@mui/icons-material/Edit'
import LockOpenIcon from '@mui/icons-material/LockOpen'
import VisibilityOffOutlinedIcon from '@mui/icons-material/VisibilityOffOutlined'
import VisibilityOutlinedIcon from '@mui/icons-material/VisibilityOutlined'

import { type LeagueDialogKind } from '../model/leagues.types'

interface LeagueActionAppearance {
  icon: ReactElement
  color?: 'warning' | 'error'
}

// How each league action looks – shared by the table rows and the hero of the details page.
export const leagueActionAppearance: Record<LeagueDialogKind, LeagueActionAppearance> = {
  edit: { icon: <EditIcon fontSize="small" /> },
  monitor: { icon: <VisibilityOutlinedIcon fontSize="small" /> },
  unmonitor: { icon: <VisibilityOffOutlinedIcon fontSize="small" />, color: 'warning' },
  unlock: { icon: <LockOpenIcon fontSize="small" />, color: 'warning' },
  delete: { icon: <DeleteOutlinedIcon fontSize="small" />, color: 'error' },
}
