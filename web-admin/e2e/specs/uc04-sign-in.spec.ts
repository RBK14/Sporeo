// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { ForgotPasswordPage, ResetPasswordPage } from '../pages/PasswordResetPages'
import { SignInPage } from '../pages/SignInPage'
import { AppShell } from '../pages/AppShell'
import { registerConfirmedUser } from '../support/accounts'
import { e2eEnv } from '../support/env'
import { waitForEmailLink } from '../support/mailpit'
import { requestTokens } from '../support/session'
import { expect, test } from '../support/test'

// UC-04
// Postcondition: the administrator is signed in and has access to the panel.
test.describe('UC-04 Sign-in to the admin panel', () => {
  test('main scenario: the administrator signs in and the dashboard opens', async ({ page }) => {
    const signIn = new SignInPage(page)
    await signIn.goto()

    await signIn.signIn(e2eEnv.admin)

    await expect(page).toHaveURL(/\/$/)
    await new AppShell(page).expectSignedIn()
  })

  test('step 5: after signing in the page that redirected to the sign-in opens', async ({ page }) => {
    await page.goto('/fixtures')
    await expect(page).toHaveURL(/\/login\?redirect=/)
    const signIn = new SignInPage(page)
    await signIn.expectOpen()

    await signIn.signIn(e2eEnv.admin)

    await expect(page).toHaveURL(/\/fixtures$/)
    await new AppShell(page).expectSignedIn()
  })

  test('3a: empty or invalid fields are marked at the field', async ({ page }) => {
    const signIn = new SignInPage(page)
    await signIn.goto()

    await signIn.submit.click()

    await expect(signIn.fieldError('Enter your e-mail address.')).toBeVisible()
    await expect(signIn.fieldError('Enter your password.')).toBeVisible()

    await signIn.email.fill('not-an-address')
    await signIn.submit.click()

    await expect(signIn.fieldError('Enter a valid e-mail address.')).toBeVisible()
    await expect(page).toHaveURL(/\/login$/)
  })

  test('3b: a forgotten password is reset through the link in the e-mail', async ({ page }) => {
    const user = await registerConfirmedUser(page.request, 'reset')
    const newPassword = 'E2e-New-Pa55word'
    const signIn = new SignInPage(page)
    await signIn.goto()

    await signIn.forgotPassword.click()
    const forgotPassword = new ForgotPasswordPage(page)
    await forgotPassword.expectOpen()
    await forgotPassword.requestLink(user.email)

    const link = await waitForEmailLink(page.request, user.email, '/reset-password')
    await new ResetPasswordPage(page).open(link)
    await new ResetPasswordPage(page).setPassword(newPassword)

    // The account has no Admin role, so the panel itself stays closed (4b); the token server proves the new password.
    await requestTokens(page.request, { email: user.email, password: newPassword })
  })

  test('4a: wrong credentials are refused, and repeated failures lock the account', async ({ page }) => {
    // An account of its own: locking the administrator would stop every other test.
    const user = await registerConfirmedUser(page.request, 'lockout')
    const signIn = new SignInPage(page)
    await signIn.goto()

    await signIn.signIn({ email: user.email, password: 'Wrong-Pa55word' })
    await expect(signIn.alert).toContainText('Incorrect e-mail address or password.')

    // Identity locks the account after 5 failed attempts in a row (the first one above included).
    await expect(async () => {
      await signIn.signIn({ email: user.email, password: 'Wrong-Pa55word' })
      await expect(signIn.alert).toContainText('The account is temporarily locked', { timeout: 2_000 })
    }).toPass({ timeout: 30_000 })

    // While locked, even the right password is refused.
    await signIn.signIn(user)
    await expect(signIn.alert).toContainText('The account is temporarily locked')
    await expect(page).toHaveURL(/\/login$/)
  })

  test('4b: an account without the administrator role is refused', async ({ page }) => {
    const user = await registerConfirmedUser(page.request, 'no-admin')
    const signIn = new SignInPage(page)
    await signIn.goto()

    await signIn.signIn(user)

    await expect(signIn.alert).toContainText('This account cannot use the admin panel.')
    await expect(page).toHaveURL(/\/login$/)
  })
})
