import { useTranslation } from 'react-i18next'
import { Alert, Snackbar } from '@mui/material'

import { type LeagueDetails } from '../../model/leagues.types'
import { type LeagueSeasonDialogsState } from '../../model/useLeagueSeasonDialogs'
import { SeasonConfirmDialog } from './SeasonConfirmDialog'
import { SeasonCreateDialog } from './SeasonCreateDialog'

interface LeagueSeasonDialogsProps {
  // Unknown while the league is loading – no season dialog can be open then.
  league: LeagueDetails | undefined
  dialogs: LeagueSeasonDialogsState
}

// View of useLeagueSeasonDialogs: the open add or confirm dialog of a season and the success snackbar.
export const LeagueSeasonDialogs = ({ league, dialogs }: LeagueSeasonDialogsProps) => {
  const { t } = useTranslation()

  return (
    <>
      {league && dialogs.dialog && (
        <SeasonConfirmDialog
          command={dialogs.dialog.kind}
          season={dialogs.dialog.season}
          league={league}
          isPending={dialogs.isCommandPending}
          error={dialogs.commandError}
          onClose={dialogs.closeDialog}
          onConfirm={dialogs.confirmCommand}
        />
      )}
      {league && dialogs.isCreateOpen && (
        <SeasonCreateDialog leagueId={league.id} onClose={dialogs.closeCreate} onCreated={dialogs.completeCreate} />
      )}

      <Snackbar
        open={dialogs.isFeedbackVisible}
        autoHideDuration={4000}
        onClose={dialogs.dismissFeedback}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
      >
        <Alert severity="success" variant="filled" onClose={dialogs.dismissFeedback}>
          {dialogs.feedback && t(`leagues.seasons.feedback.${dialogs.feedback}`)}
        </Alert>
      </Snackbar>
    </>
  )
}
