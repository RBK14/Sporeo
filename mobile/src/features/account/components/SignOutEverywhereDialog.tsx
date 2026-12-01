// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet } from 'react-native'
import { Button, Dialog, Portal, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { FormErrorBanner } from '@/shared/components/FormErrorBanner'

import { type useProfileViewModel } from '../model/useProfileViewModel'

interface SignOutEverywhereDialogProps {
  dialog: ReturnType<typeof useProfileViewModel>['signOutEverywhere']
}

// Asks before signing the account out of every device, this one included.
export function SignOutEverywhereDialog({ dialog }: SignOutEverywhereDialogProps) {
  const { t } = useTranslation()

  return (
    <Portal>
      <Dialog visible={dialog.isOpen} onDismiss={dialog.isPending ? undefined : dialog.close}>
        <Dialog.Icon icon="devices" />
        <Dialog.Title style={styles.title}>{t('account.signOutEverywhere.title')}</Dialog.Title>
        <Dialog.Content style={styles.content}>
          <Text variant="bodyMedium">{t('account.signOutEverywhere.body')}</Text>
          <FormErrorBanner error={dialog.failure} />
        </Dialog.Content>
        <Dialog.Actions>
          <Button onPress={dialog.close} disabled={dialog.isPending}>
            {t('common.actions.cancel')}
          </Button>
          <Button onPress={dialog.confirm} loading={dialog.isPending} disabled={dialog.isPending}>
            {t('account.signOutEverywhere.confirm')}
          </Button>
        </Dialog.Actions>
      </Dialog>
    </Portal>
  )
}

const styles = StyleSheet.create({
  title: {
    textAlign: 'center',
  },
  content: {
    gap: 12,
  },
})
