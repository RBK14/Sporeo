// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Href } from 'expo-router'

// Built as unknown: the generated typed routes do not reliably list the app routes.
const SIGN_IN: unknown = '/sign-in'
const REGISTER: unknown = '/register'
const FORGOT_PASSWORD: unknown = '/forgot-password'

// The screens of the (auth) group. They open as a modal over the screen that asked for them, which the user is back on
// after signing in.
export const authHrefs = {
  signIn: SIGN_IN as Href,
  register: REGISTER as Href,
  forgotPassword: FORGOT_PASSWORD as Href,
}
