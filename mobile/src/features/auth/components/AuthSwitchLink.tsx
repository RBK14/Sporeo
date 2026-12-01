// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { Button, Text } from 'react-native-paper'

import { colors } from '@/shared/theme'

interface AuthSwitchLinkProps {
  // Left out when the action says it all, e.g. "Back to sign-in".
  question?: string
  action: string
  onPress: () => void
}

// "Don't have an account? Create one" under the card of an auth screen, in white over the brand background.
export function AuthSwitchLink({ question, action, onPress }: AuthSwitchLinkProps) {
  return (
    <View style={styles.row}>
      {question && (
        <Text variant="bodyMedium" style={styles.question}>
          {question}
        </Text>
      )}
      <Button mode="text" compact textColor={colors.common.white} labelStyle={styles.action} onPress={onPress}>
        {action}
      </Button>
    </View>
  )
}

const styles = StyleSheet.create({
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    flexWrap: 'wrap',
    justifyContent: 'center',
  },
  question: {
    color: colors.common.white,
    opacity: 0.85,
  },
  action: {
    fontWeight: '700',
  },
})
