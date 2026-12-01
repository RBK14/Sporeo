// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet } from 'react-native'
import { Button, Dialog, Portal } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { FormTextField } from '@/features/auth/components/FormTextField'
import { FormErrorBanner } from '@/shared/components/FormErrorBanner'

import { type useEditDisplayName } from '../model/useEditDisplayName'

interface EditDisplayNameDialogProps {
  editor: ReturnType<typeof useEditDisplayName>
}

// View of useEditDisplayName.
export function EditDisplayNameDialog({ editor }: EditDisplayNameDialogProps) {
  const { t } = useTranslation()
  const save = () => void editor.save()

  return (
    <Portal>
      <Dialog visible={editor.isOpen} onDismiss={editor.isSaving ? undefined : editor.close}>
        <Dialog.Title>{t('account.editName.title')}</Dialog.Title>
        <Dialog.Content style={styles.content}>
          <FormErrorBanner error={editor.failure} />
          <FormTextField
            control={editor.form.control}
            name="displayName"
            label={t('auth.form.displayName')}
            helperText={t('auth.form.displayNameHint')}
            autoCapitalize="words"
            autoComplete="nickname"
            textContentType="nickname"
            autoFocus
            editable={!editor.isSaving}
            returnKeyType="done"
            onSubmitEditing={save}
          />
        </Dialog.Content>
        <Dialog.Actions>
          <Button onPress={editor.close} disabled={editor.isSaving}>
            {t('common.actions.cancel')}
          </Button>
          <Button onPress={save} loading={editor.isSaving} disabled={editor.isSaving}>
            {t('account.editName.save')}
          </Button>
        </Dialog.Actions>
      </Dialog>
    </Portal>
  )
}

const styles = StyleSheet.create({
  content: {
    gap: 12,
  },
})
