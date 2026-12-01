// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Linking } from 'react-native'
import { Divider } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { AccountActionRow } from './AccountActionRow'

const MAPS_TERMS_URL = 'https://maps.google.com/help/terms_maps.html'
const PRIVACY_URL = 'https://policies.google.com/privacy'

// The Google Places terms: the links open in the browser, and nothing happens if there is none.
export function LegalLinks() {
  const { t } = useTranslation()

  return (
    <>
      <AccountActionRow
        icon="file-document-outline"
        label={t('account.legal.mapsTerms')}
        description={t('account.legal.description')}
        onPress={() => openUrl(MAPS_TERMS_URL)}
        isExternal
      />
      <Divider />
      <AccountActionRow
        icon="shield-account-outline"
        label={t('account.legal.privacy')}
        description={t('account.legal.description')}
        onPress={() => openUrl(PRIVACY_URL)}
        isExternal
      />
    </>
  )
}

function openUrl(url: string) {
  // A device without a browser cannot open the page; there is nothing more to do.
  void Linking.openURL(url).catch(() => undefined)
}
