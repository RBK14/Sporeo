import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Alert, Box, Button, Snackbar } from '@mui/material'

import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { usePageTitle } from '@/shared/layout/usePageTitle'
import { formatDateTime } from '@/shared/utils/formatters'

import { FixtureConfirmDialog } from '../components/FixtureConfirmDialog'
import { FixtureEditDialog } from '../components/FixtureEditDialog'
import { FixtureDescriptionCard } from '../components/details/FixtureDescriptionCard'
import { FixtureGalleryCard } from '../components/details/FixtureGalleryCard'
import { FixtureHero } from '../components/details/FixtureHero'
import { FixtureInfoCard } from '../components/details/FixtureInfoCard'
import { useFixtureDetailsViewModel } from '../model/useFixtureDetailsViewModel'

const ButtonLink = createLink(Button)

// The TopBar shows "Fixtures › <fixture name>" – no subtitle on this page.
export const FixtureDetailsPage = () => {
  const { t } = useTranslation()
  const vm = useFixtureDetailsViewModel()
  usePageTitle(vm.fixture?.name)

  const backButton = (
    <ButtonLink to="/fixtures" color="inherit" size="small">
      {t('fixtures.details.backToList')}
    </ButtonLink>
  )
  const retryButton = (
    <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
      {t('fixtures.retry')}
    </Button>
  )

  const fixture = vm.fixture
  const provider = fixture?.sync.externalProvider

  return (
    <Box>
      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {vm.isNotFound && (
        <ErrorState
          title={t('fixtures.details.notFound.title')}
          message={t('fixtures.details.notFound.message')}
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

      {fixture && (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          {vm.isStale && (
            <Alert severity="warning" sx={{ borderRadius: 2 }} action={retryButton}>
              {t('fixtures.details.staleData')}
            </Alert>
          )}

          <FixtureHero
            fixture={fixture}
            onAction={(kind) =>
              vm.openDialog({ kind, fixture: { id: fixture.id, name: fixture.name, externalProvider: provider ?? null } })
            }
          />

          {fixture.audit.isDeleted ? (
            <Alert severity="error" variant="outlined" sx={{ borderRadius: 2 }}>
              {t('fixtures.details.deletedBanner', {
                date: fixture.audit.deletedOn ? formatDateTime(fixture.audit.deletedOn) : '—',
              })}
            </Alert>
          ) : (
            fixture.sync.isManuallyEdited &&
            provider && (
              <Alert severity="warning" variant="outlined" sx={{ borderRadius: 2 }}>
                {t('fixtures.details.lockedBanner', { provider: provider.name })}
              </Alert>
            )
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
              <FixtureDescriptionCard />
              <FixtureGalleryCard />
            </Box>
            <FixtureInfoCard fixture={fixture} />
          </Box>
        </Box>
      )}

      {vm.dialog?.kind === 'edit' && (
        <FixtureEditDialog fixtureId={vm.dialog.fixture.id} onClose={vm.closeDialog} onSaved={vm.completeEdit} />
      )}
      {vm.dialog && vm.dialog.kind !== 'edit' && (
        <FixtureConfirmDialog
          command={vm.dialog.kind}
          fixture={vm.dialog.fixture}
          isPending={vm.isCommandPending}
          error={vm.commandError}
          onClose={vm.closeDialog}
          onConfirm={vm.confirmCommand}
        />
      )}

      <Snackbar
        open={vm.isFeedbackVisible}
        autoHideDuration={4000}
        onClose={vm.dismissFeedback}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
      >
        <Alert severity="success" variant="filled" onClose={vm.dismissFeedback}>
          {vm.feedback && t(`fixtures.feedback.${vm.feedback}`)}
        </Alert>
      </Snackbar>
    </Box>
  )
}
