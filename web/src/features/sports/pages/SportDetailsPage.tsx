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

import { SportDialogs } from '../components/SportDialogs'
import { SportHero } from '../components/details/SportHero'
import { SportInfoCard } from '../components/details/SportInfoCard'
import { SportLeaguesCard } from '../components/details/SportLeaguesCard'
import { useSportDetailsViewModel } from '../model/useSportDetailsViewModel'

const ButtonLink = createLink(Button)

// The TopBar shows "Sports › <sport name>" – no subtitle on this page.
export const SportDetailsPage = () => {
  const { t } = useTranslation()
  const vm = useSportDetailsViewModel()
  usePageTitle(vm.sport?.name)

  const backButton = (
    <ButtonLink to="/sports" color="inherit" size="small">
      {t('sports.details.backToList')}
    </ButtonLink>
  )
  const retryButton = (
    <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
      {t('sports.retry')}
    </Button>
  )

  const sport = vm.sport

  return (
    <Box>
      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {vm.isNotFound && (
        <ErrorState
          title={t('sports.details.notFound.title')}
          message={t('sports.details.notFound.message')}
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

      {sport && (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          {vm.isStale && (
            <Alert severity="warning" sx={{ borderRadius: 2 }} action={retryButton}>
              {t('sports.details.staleData')}
            </Alert>
          )}

          <SportHero sport={sport} onAction={(kind) => vm.dialogs.openDialog({ kind, sport })} />

          {sport.audit.isDeleted && (
            <Alert severity="error" variant="outlined" sx={{ borderRadius: 2 }}>
              {t('sports.details.deletedBanner', {
                date: sport.audit.deletedOn ? formatDateTime(sport.audit.deletedOn) : '—',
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
              <DescriptionPlaceholderCard emptyMessage={t('sports.details.description.empty')} />
              <SportLeaguesCard
                leagues={vm.leagues}
                page={vm.leaguesPage}
                isLoading={vm.isLeaguesLoading}
                isError={vm.isLeaguesError}
                isFetching={vm.isLeaguesFetching}
                onRetry={vm.retryLeagues}
                onPageChange={vm.changeLeaguesPage}
              />
              <GalleryPlaceholderCard emptyMessage={t('sports.details.gallery.empty')} />
            </Box>
            <SportInfoCard sport={sport} />
          </Box>
        </Box>
      )}

      <SportDialogs dialogs={vm.dialogs} />
      <FeedbackSnackbar feedback={vm.feedback} />
    </Box>
  )
}
