// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { ActivityIndicator, Avatar, Button, IconButton, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { type UserProfileResponse } from '@/features/auth/api/generated/models'
import { type ApiError } from '@/shared/api/apiError'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { useAppTheme } from '@/shared/theme'
import { formatIsoDate } from '@/shared/utils/formatters'

const AVATAR_SIZE = 72

interface ProfileCardProps {
  profile: UserProfileResponse | undefined
  email: string | null
  // The profile could not be loaded: said in place of the name, with a retry.
  error: ApiError | null
  isRetrying: boolean
  onRetry: () => void
  onEditName: () => void
}

// The first character of a word, whole also when it takes two UTF-16 units (an emoji, some non-Latin letters).
const firstCharacter = (word: string | null | undefined) => (word ? Array.from(word)[0] : undefined)

// Up to two letters of the name ("Jan Kowalski" → "JK"), or the first letter of the address before the profile loads.
const initialsOf = (displayName: string | undefined, email: string | null) => {
  const words = displayName?.trim().split(/\s+/).filter(Boolean) ?? []
  const letters =
    words.length > 1
      ? [firstCharacter(words[0]), firstCharacter(words[words.length - 1])]
      : [firstCharacter(words[0]) ?? firstCharacter(email)]

  return letters.join('').toUpperCase()
}

// The top of the profile: the avatar with the initials, the display name (editable) and the e-mail address.
export function ProfileCard({ profile, email, error, isRetrying, onRetry, onEditName }: ProfileCardProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const initials = initialsOf(profile?.displayName, email)

  const renderName = () => {
    if (profile) {
      return (
        <View style={styles.nameRow}>
          <Text variant="titleLarge" numberOfLines={2} style={styles.name}>
            {profile.displayName}
          </Text>
          <IconButton
            icon="pencil-outline"
            size={20}
            mode="contained-tonal"
            onPress={onEditName}
            accessibilityLabel={t('account.editName.action')}
            style={styles.edit}
          />
        </View>
      )
    }

    if (error) {
      return (
        <View style={styles.error} accessibilityLiveRegion="polite">
          <Text variant="bodyMedium" style={[styles.center, { color: theme.colors.onSurfaceVariant }]}>
            {getErrorMessage(t, error)}
          </Text>
          <Button mode="text" compact onPress={onRetry} loading={isRetrying} disabled={isRetrying}>
            {t('common.states.retry')}
          </Button>
        </View>
      )
    }

    return <ActivityIndicator style={styles.loading} accessibilityLabel={t('common.states.loading')} />
  }

  return (
    <View
      style={[
        styles.card,
        {
          backgroundColor: theme.colors.surface,
          borderColor: theme.colors.outlineVariant,
          borderRadius: theme.custom.radius.card,
        },
      ]}
    >
      {initials ? (
        <Avatar.Text
          size={AVATAR_SIZE}
          label={initials}
          color={theme.colors.onPrimary}
          style={{ backgroundColor: theme.colors.primary }}
        />
      ) : (
        <Avatar.Icon
          size={AVATAR_SIZE}
          icon="account"
          color={theme.colors.onPrimary}
          style={{ backgroundColor: theme.colors.primary }}
        />
      )}

      {renderName()}

      {email ? (
        <Text variant="bodyMedium" numberOfLines={1} style={[styles.center, { color: theme.colors.onSurfaceVariant }]}>
          {email}
        </Text>
      ) : null}
      {profile && (
        <Text variant="labelMedium" style={[styles.center, { color: theme.colors.outline }]}>
          {t('account.profile.memberSince', { date: formatIsoDate(profile.createdAt) })}
        </Text>
      )}
    </View>
  )
}

const styles = StyleSheet.create({
  card: {
    alignItems: 'center',
    gap: 6,
    paddingHorizontal: 20,
    paddingTop: 24,
    paddingBottom: 20,
    borderWidth: StyleSheet.hairlineWidth,
  },
  nameRow: {
    flexDirection: 'row',
    alignItems: 'center',
    justifyContent: 'center',
    gap: 4,
    marginTop: 8,
    // The edit button sits beside the name, so the name is centred by the same amount on the other side.
    paddingLeft: 40,
  },
  name: {
    flexShrink: 1,
    fontWeight: '800',
    textAlign: 'center',
  },
  edit: {
    margin: 0,
  },
  error: {
    alignItems: 'center',
    marginTop: 8,
  },
  loading: {
    marginVertical: 12,
  },
  center: {
    textAlign: 'center',
  },
})
