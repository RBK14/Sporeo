// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import {
  Accordion,
  AccordionDetails,
  AccordionSummary,
  Box,
  Switch,
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableRow,
  Typography,
} from '@mui/material'
import ExpandMoreIcon from '@mui/icons-material/ExpandMore'

import { EmptyState } from '@/shared/components/EmptyState'
import { StatusChip } from '@/shared/components/StatusChip'

import { type CatalogLeague, type CatalogSport } from '../model/catalog.types'

const headerCellSx = {
  typography: 'caption',
  fontWeight: 'fontWeightBold',
  color: 'text.secondary',
  textTransform: 'uppercase',
  letterSpacing: '0.05em',
  whiteSpace: 'nowrap',
} as const

interface CatalogSportAccordionProps {
  sport: CatalogSport
  defaultExpanded: boolean
  isDisabled: boolean
  isLeagueMonitored: (league: CatalogLeague) => boolean
  isLeagueChanged: (league: CatalogLeague) => boolean
  onToggleLeague: (sport: CatalogSport, league: CatalogLeague, isMonitored: boolean) => void
}

export const CatalogSportAccordion = ({
  sport,
  defaultExpanded,
  isDisabled,
  isLeagueMonitored,
  isLeagueChanged,
  onToggleLeague,
}: CatalogSportAccordionProps) => {
  const { t } = useTranslation()
  const monitoredCount = sport.leagues.filter(isLeagueMonitored).length

  return (
    <Accordion
      defaultExpanded={defaultExpanded}
      disableGutters
      variant="outlined"
      // MUI rounds only the first and last accordion of a group; these cards are separate.
      sx={{ '&, &:first-of-type, &:last-of-type': { borderRadius: 2 }, '&::before': { display: 'none' }, overflow: 'hidden' }}
    >
      <AccordionSummary expandIcon={<ExpandMoreIcon />}>
        <Box sx={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: 1.5, flex: 1, minWidth: 0, mr: 1 }}>
          <Typography variant="subtitle1" component="h2" sx={{ fontWeight: 'fontWeightBold' }}>
            {sport.name}
          </Typography>
          {sport.id && <StatusChip label={t('catalog.importedSport')} color="info" />}
          <Typography variant="caption" sx={{ color: 'text.disabled', ml: 'auto' }}>
            {t('catalog.leagueStats', { count: sport.leagues.length, monitored: monitoredCount })}
          </Typography>
        </Box>
      </AccordionSummary>
      <AccordionDetails sx={{ p: 0 }}>
        {sport.leagues.length === 0 ? (
          <EmptyState message={t('catalog.noLeagues')} />
        ) : (
          <Box sx={{ overflowX: 'auto' }}>
            <Table size="small">
              <TableHead>
                <TableRow sx={{ bgcolor: 'background.default' }}>
                  <TableCell sx={headerCellSx}>{t('catalog.columns.league')}</TableCell>
                  <TableCell sx={headerCellSx}>{t('catalog.columns.providerId')}</TableCell>
                  <TableCell sx={headerCellSx}>{t('catalog.columns.providerKey')}</TableCell>
                  <TableCell sx={headerCellSx}>{t('catalog.columns.status')}</TableCell>
                  <TableCell sx={headerCellSx} align="right">
                    {t('catalog.columns.monitor')}
                  </TableCell>
                </TableRow>
              </TableHead>
              <TableBody>
                {sport.leagues.map((league) => (
                  <TableRow
                    key={`${league.providerKey}:${league.providerId}`}
                    sx={{
                      bgcolor: isLeagueChanged(league) ? 'action.selected' : undefined,
                      '&:last-of-type td': { borderBottom: 0 },
                    }}
                  >
                    <TableCell sx={{ fontWeight: 'fontWeightMedium' }}>{league.name}</TableCell>
                    <TableCell sx={{ color: 'text.disabled', fontFamily: 'monospace' }}>{league.providerId}</TableCell>
                    <TableCell sx={{ color: 'text.disabled', fontFamily: 'monospace' }}>{league.providerKey}</TableCell>
                    <TableCell>
                      {league.id ? (
                        <StatusChip label={t('catalog.importedLeague')} color="success" />
                      ) : (
                        <Typography variant="body2" component="span" sx={{ color: 'text.disabled' }}>
                          —
                        </Typography>
                      )}
                    </TableCell>
                    <TableCell align="right">
                      <Switch
                        size="small"
                        checked={isLeagueMonitored(league)}
                        disabled={isDisabled}
                        onChange={(_, checked) => onToggleLeague(sport, league, checked)}
                        slotProps={{ input: { 'aria-label': t('catalog.monitorLeague', { name: league.name }) } }}
                      />
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </Box>
        )}
      </AccordionDetails>
    </Accordion>
  )
}
