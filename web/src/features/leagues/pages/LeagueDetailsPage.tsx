import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Alert, Box, Button } from '@mui/material'

import { DescriptionPlaceholderCard } from '@/shared/components/details/DescriptionPlaceholderCard'
import { GalleryPlaceholderCard } from '@/shared/components/details/GalleryPlaceholderCard'
import { ErrorState } from '@/shared/components/ErrorState'
import { FeedbackSnackbar } from '@/shared/components/FeedbackSnackbar'
import { LoadingState } from '@/shared/components/LoadingState'
import { usePageTitle } from '@/shared/layout/usePageTitle'
import { formatDateTime } from '@/shared/utils/formatters'

import { LeagueDialogs } from '../components/LeagueDialogs'
import { LeagueHero } from '../components/details/LeagueHero'
import { LeagueInfoCard } from '../components/details/LeagueInfoCard'
import { LeagueSeasonDialogs } from '../components/details/LeagueSeasonDialogs'
import { LeagueSeasonsCard } from '../components/details/LeagueSeasonsCard'
import { canManageSeasons } from '../model/leagueActions'
import { fromLeagueDetails } from '../model/mapLeagues'
import { useLeagueDetailsViewModel } from '../model/useLeagueDetailsViewModel'

const ButtonLink = createLink(Button)

// The TopBar shows "Leagues › <league name>" – no subtitle on this page.
export const LeagueDetailsPage = () => {
  const { t } = useTranslation()
  const vm = useLeagueDetailsViewModel()
  usePageTitle(vm.league?.name)

  const backButton = (
    <ButtonLink to="/leagues" color="inherit" size="small">
      {t('leagues.details.backToList')}
    </ButtonLink>
  )
  const retryButton = (
    <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
      {t('leagues.retry')}
    </Button>
  )

  const league = vm.league

  return (
    <Box>
      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {vm.isNotFound && (
        <ErrorState
          title={t('leagues.details.notFound.title')}
          message={t('leagues.details.notFound.message')}
          action={backButton}
        />
      )}

      {vm.isLoadError && !vm.isNotFound && (
        <ErrorState
          title={t('common.states.errorTitle')}
          message={t('common.states.errorMessage')}
          action={
            <>
              {backButton}
              {retryButton}
            </>
          }
        />
      )}

      {league && (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          {vm.isStale && (
            <Alert severity="warning" sx={{ borderRadius: 2 }} action={retryButton}>
              {t('leagues.details.staleData')}
            </Alert>
          )}

          <LeagueHero
            league={league}
            onAction={(kind) => vm.dialogs.openDialog({ kind, league: fromLeagueDetails(league) })}
          />

          {league.audit.isDeleted && (
            <Alert severity="error" variant="outlined" sx={{ borderRadius: 2 }}>
              {t('leagues.details.deletedBanner', {
                date: league.audit.deletedOn ? formatDateTime(league.audit.deletedOn) : '—',
              })}
            </Alert>
          )}

          {/* Content on the left, facts on the right; one column on narrow screens (facts below the content). */}
          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: { xs: 'minmax(0, 1fr)', md: 'minmax(0, 2fr) minmax(300px, 1fr)' },
              alignItems: 'start',
              gap: 2,
            }}
          >
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, minWidth: 0 }}>
              <DescriptionPlaceholderCard emptyMessage={t('leagues.details.description.empty')} />
              <LeagueSeasonsCard
                league={league}
                canManage={canManageSeasons(fromLeagueDetails(league))}
                onAdd={vm.seasonDialogs.openCreate}
                onOpenDialog={vm.seasonDialogs.openDialog}
              />
              <GalleryPlaceholderCard emptyMessage={t('leagues.details.gallery.empty')} />
            </Box>
            <LeagueInfoCard league={league} />
          </Box>
        </Box>
      )}

      <LeagueDialogs dialogs={vm.dialogs} />
      <LeagueSeasonDialogs league={league} dialogs={vm.seasonDialogs} />
      <FeedbackSnackbar feedback={vm.feedback} />
    </Box>
  )
}
