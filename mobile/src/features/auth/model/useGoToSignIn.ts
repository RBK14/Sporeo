// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { router, useNavigation } from 'expo-router'

import { authHrefs } from './authRoutes'

const SIGN_IN_ROUTE = 'sign-in'

// "Back to sign-in" from another screen of the (auth) modal: back when the sign-in opened this screen and is right
// below it, replaced otherwise – so the modal never holds two sign-in screens, and the back gesture closes it.
export const useGoToSignIn = () => {
  const navigation = useNavigation()

  return () => {
    const { routes, index } = navigation.getState() ?? { routes: [], index: 0 }

    if (routes[index - 1]?.name === SIGN_IN_ROUTE) {
      navigation.goBack()
    } else {
      router.replace(authHrefs.signIn)
    }
  }
}
