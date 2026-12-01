// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

export default {
  backToSignIn: 'Back to sign-in',
  retryIn: 'Try again in {{seconds}} s',
  form: {
    email: 'E-mail',
    password: 'Password',
    newPassword: 'New password',
    confirmPassword: 'Repeat the new password',
    errors: {
      emailRequired: 'Enter your e-mail address.',
      emailInvalid: 'Enter a valid e-mail address.',
      passwordRequired: 'Enter your password.',
      passwordRules: 'Use at least 8 characters with a digit, a lowercase and an uppercase letter.',
      passwordsDoNotMatch: 'The passwords do not match.',
    },
  },
  signIn: {
    title: 'Sign in',
    subtitle: 'Use your administrator account.',
    submit: 'Sign in',
    forgotPassword: 'Forgot your password?',
    resendConfirmation: 'Send a new confirmation link',
    confirmationSent: 'If the account needs a confirmation, a new link is on its way to your inbox.',
    ended: {
      expired: 'Your session has expired. Sign in again.',
      forbidden: 'This account cannot use the admin panel.',
      unavailable: 'Your session could not be restored because the server is unavailable. Try again later.',
    },
  },
  forgotPassword: {
    title: 'Reset your password',
    description: 'Enter the e-mail address of your account and we will send you a link to set a new password.',
    submit: 'Send the link',
    sent: 'If an account uses this address, a link to reset the password is on its way. It is valid for one hour.',
  },
  resetPassword: {
    title: 'Set a new password',
    description: 'Choose a new password for your account.',
    submit: 'Set the password',
    success: 'Your password has been changed. You can now sign in with the new one.',
    invalidLink: 'This link is invalid or has expired.',
    requestNew: 'Request a new link',
  },
  confirmEmail: {
    title: 'Confirm your e-mail',
    pending: 'Confirming your e-mail address…',
    success: 'Your e-mail address is confirmed. You can now sign in.',
    retry: 'Try again',
    invalidLink: 'This confirmation link is invalid or has expired. Enter your e-mail address to get a new one.',
    resendSubmit: 'Send a new link',
    resendSent: 'If the account needs a confirmation, a new link is on its way to your inbox.',
  },
} as const
