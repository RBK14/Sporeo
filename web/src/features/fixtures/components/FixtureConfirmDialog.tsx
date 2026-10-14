import { useTranslation } from 'react-i18next'

import { type ProblemKind } from '@/shared/api/problemKind'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'

import { type FixtureCommand, type FixtureDialogTarget } from '../model/fixtures.types'

interface FixtureConfirmDialogProps {
  command: FixtureCommand
  fixture: FixtureDialogTarget
  isPending: boolean
  error?: ProblemKind
  onClose: () => void
  onConfirm: () => void
}

// Confirms a command sent without a body: return to synchronization or soft-delete.
export const FixtureConfirmDialog = ({ command, fixture, isPending, error, onClose, onConfirm }: FixtureConfirmDialogProps) => {
  const { t } = useTranslation()
  const isDelete = command === 'delete'

  return (
    <ConfirmDialog
      title={t(`fixtures.confirm.${command}.title`)}
      message={t(`fixtures.confirm.${command}.message`, { name: fixture.name, provider: fixture.externalProvider?.displayName ?? '' })}
      consequences={isDelete && fixture.externalProvider ? [t('fixtures.confirm.delete.syncWontRestore')] : []}
      note={isDelete ? t('fixtures.confirm.delete.softDelete') : undefined}
      color={isDelete ? 'error' : 'warning'}
      errorMessage={error && t(`fixtures.problems.${error}`)}
      backLabel={t('fixtures.confirm.back')}
      confirmLabel={t(`fixtures.confirm.${command}.confirm`)}
      isPending={isPending}
      onClose={onClose}
      onConfirm={onConfirm}
    />
  )
}
