// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { RefreshControl, ScrollView, StyleSheet, View } from 'react-native'
import { Divider, Text } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { SignInPrompt } from '@/features/auth/components/SignInPrompt'
import { OfflineBanner } from '@/shared/components/OfflineBanner'
import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useAppTheme } from '@/shared/theme'
import { goBack } from '@/shared/utils/navigation'

import { AccountActionRow } from '../components/AccountActionRow'
import { EditDisplayNameDialog } from '../components/EditDisplayNameDialog'
import { LegalLinks } from '../components/LegalLinks'
import { ProfileCard } from '../components/ProfileCard'
import { SignOutEverywhereDialog } from '../components/SignOutEverywhereDialog'
import { useEditDisplayName } from '../model/useEditDisplayName'
import { useProfileViewModel } from '../model/useProfileViewModel'

// View of useProfileViewModel.
export function ProfileScreen() {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const vm = useProfileViewModel()

  return (
    <View style={[styles.screen, { backgroundColor: theme.colors.background }]}>
      <ScreenHeader title={t('account.profile.title')} onBack={goBack} />
      {vm.isSignedIn ? <SignedInProfile vm={vm} /> : <GuestProfile />}
    </View>
  )
}

// The guest keeps the legal links too; the prompt fills the space above them, so the links stay at the bottom.
function GuestProfile() {
  const { t } = useTranslation()
  const insets = useSafeAreaInsets()

  return (
    <ScrollView
      contentContainerStyle={[
        styles.guestContent,
        { paddingLeft: insets.left + 16, paddingRight: insets.right + 16, paddingBottom: insets.bottom + 24 },
      ]}
    >
      <SignInPrompt title={t('account.profile.guestTitle')} message={t('account.profile.guestBody')} />

      <Section title={t('account.profile.sections.legal')}>
        <LegalLinks />
      </Section>
    </ScrollView>
  )
}

interface SignedInProfileProps {
  vm: ReturnType<typeof useProfileViewModel>
}

function SignedInProfile({ vm }: SignedInProfileProps) {
  const { t } = useTranslation()
  const insets = useSafeAreaInsets()
  const editor = useEditDisplayName()

  return (
    <>
      <OfflineBanner hasData={vm.profile !== undefined} />
      <ScrollView
        contentContainerStyle={[
          styles.content,
          { paddingLeft: insets.left + 16, paddingRight: insets.right + 16, paddingBottom: insets.bottom + 24 },
        ]}
        refreshControl={<RefreshControl refreshing={vm.isRefreshing} onRefresh={vm.refresh} />}
      >
        <ProfileCard
          profile={vm.profile}
          email={vm.email}
          error={vm.profileError}
          isRetrying={vm.isRetryingProfile}
          onRetry={vm.retryProfile}
          onEditName={() => vm.profile && editor.open(vm.profile.displayName)}
        />

        <Section title={t('account.profile.sections.session')}>
          <AccountActionRow
            icon="logout"
            label={t('account.signOut.action')}
            description={t('account.signOut.description')}
            onPress={vm.signOut}
          />
          <Divider />
          <AccountActionRow
            icon="devices"
            label={t('account.signOutEverywhere.action')}
            description={t('account.signOutEverywhere.description')}
            onPress={vm.signOutEverywhere.open}
          />
        </Section>

        <Section title={t('account.profile.sections.legal')}>
          <LegalLinks />
        </Section>

        <Section title={t('account.profile.sections.danger')}>
          <AccountActionRow
            icon="account-remove-outline"
            label={t('account.deleteAccount.action')}
            description={t('account.deleteAccount.description')}
            onPress={vm.openDeleteAccount}
            isDestructive
          />
        </Section>
      </ScrollView>

      <EditDisplayNameDialog editor={editor} />
      <SignOutEverywhereDialog dialog={vm.signOutEverywhere} />
    </>
  )
}

interface SectionProps {
  title: string
  children: ReactNode
}

// A titled group of actions on one card.
function Section({ title, children }: SectionProps) {
  const theme = useAppTheme()

  return (
    <View style={styles.section}>
      <Text variant="labelLarge" style={[styles.sectionTitle, { color: theme.colors.onSurfaceVariant }]}>
        {title}
      </Text>
      <View
        style={[
          styles.sectionCard,
          {
            backgroundColor: theme.colors.surface,
            borderColor: theme.colors.outlineVariant,
            borderRadius: theme.custom.radius.card,
          },
        ]}
      >
        {children}
      </View>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
  content: {
    gap: 20,
    paddingTop: 16,
  },
  guestContent: {
    flexGrow: 1,
    gap: 20,
  },
  section: {
    gap: 8,
  },
  sectionTitle: {
    paddingHorizontal: 4,
    fontWeight: '700',
  },
  sectionCard: {
    overflow: 'hidden',
    borderWidth: StyleSheet.hairlineWidth,
  },
})
