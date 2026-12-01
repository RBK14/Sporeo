// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Stack } from 'expo-router'
import { KeyboardAvoidingView, Platform, ScrollView, StyleSheet, View } from 'react-native'
import { Button, Icon, Text } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { PasswordField } from '@/features/auth/components/PasswordField'
import { SubmitButton } from '@/features/auth/components/SubmitButton'
import { FormErrorBanner } from '@/shared/components/FormErrorBanner'
import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useBlockBack } from '@/shared/hooks/useBlockBack'
import { useAppTheme } from '@/shared/theme'
import { goBack } from '@/shared/utils/navigation'

import { useDeleteAccountViewModel } from '../model/useDeleteAccountViewModel'

const CONSEQUENCES = ['data', 'sessions', 'email'] as const

// View of useDeleteAccountViewModel: what the deletion does, then the password that confirms it.
export function DeleteAccountScreen() {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()
  const vm = useDeleteAccountViewModel()
  const submit = () => void vm.deleteAccount()
  // Leaving while the deletion runs would look like cancelling it.
  const back = () => {
    if (!vm.isRequestPending) {
      goBack()
    }
  }

  useBlockBack(vm.isRequestPending)

  return (
    <View style={[styles.screen, { backgroundColor: theme.colors.background }]}>
      <Stack.Screen options={{ gestureEnabled: !vm.isRequestPending }} />
      <ScreenHeader title={t('account.deleteAccount.title')} onBack={back} />
      <KeyboardAvoidingView style={styles.screen} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
        <ScrollView
          keyboardShouldPersistTaps="handled"
          contentContainerStyle={[
            styles.content,
            { paddingLeft: insets.left + 16, paddingRight: insets.right + 16, paddingBottom: insets.bottom + 24 },
          ]}
        >
          <View
            style={[
              styles.warning,
              { backgroundColor: theme.colors.errorContainer, borderRadius: theme.custom.radius.card },
            ]}
          >
            <View style={styles.warningTitle}>
              <Icon source="alert-outline" size={24} color={theme.colors.onErrorContainer} />
              <Text variant="titleMedium" style={[styles.bold, { color: theme.colors.onErrorContainer }]}>
                {t('account.deleteAccount.warningTitle')}
              </Text>
            </View>
            {CONSEQUENCES.map((consequence) => (
              <View key={consequence} style={styles.consequence}>
                <Icon source="circle-small" size={20} color={theme.colors.onErrorContainer} />
                <Text variant="bodyMedium" style={[styles.consequenceText, { color: theme.colors.onErrorContainer }]}>
                  {t(`account.deleteAccount.consequences.${consequence}`)}
                </Text>
              </View>
            ))}
          </View>

          <Text variant="bodyMedium" style={{ color: theme.colors.onSurfaceVariant }}>
            {t('account.deleteAccount.passwordPrompt')}
          </Text>

          <FormErrorBanner error={vm.failure} />

          <PasswordField
            control={vm.form.control}
            name="password"
            label={t('auth.form.password')}
            purpose="current-password"
            editable={!vm.isDeleting}
            returnKeyType="go"
            onSubmitEditing={submit}
          />

          <SubmitButton
            label={t('account.deleteAccount.submit')}
            onPress={submit}
            isBusy={vm.isDeleting}
            retrySecondsLeft={vm.retrySecondsLeft}
            isDestructive
          />
          <Button mode="text" onPress={goBack} disabled={vm.isDeleting}>
            {t('common.actions.cancel')}
          </Button>
        </ScrollView>
      </KeyboardAvoidingView>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
  content: {
    gap: 16,
    paddingTop: 16,
  },
  warning: {
    gap: 6,
    padding: 16,
  },
  warningTitle: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 10,
    marginBottom: 4,
  },
  bold: {
    fontWeight: '700',
  },
  consequence: {
    flexDirection: 'row',
    alignItems: 'flex-start',
    gap: 4,
  },
  consequenceText: {
    flex: 1,
  },
})
