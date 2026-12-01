// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

export default {
  close: 'Close',
  session: {
    expired: 'Your session has expired. Sign in again.',
  },
  form: {
    email: 'E-mail',
    password: 'Password',
    confirmPassword: 'Repeat the password',
    displayName: 'Display name',
    showPassword: 'Show password',
    hidePassword: 'Hide password',
    passwordHint: 'At least 8 characters with a digit, a lowercase and an uppercase letter.',
    displayNameHint: 'Shown to other users, 2 to 50 characters.',
    errors: {
      emailRequired: 'Enter your e-mail address.',
      emailInvalid: 'Enter a valid e-mail address.',
      passwordRequired: 'Enter your password.',
      passwordRules: 'Use at least 8 characters with a digit, a lowercase and an uppercase letter.',
      passwordsDoNotMatch: 'The passwords do not match.',
      displayNameLength: 'Use 2 to 50 characters.',
    },
  },
  signIn: {
    title: 'Welcome back',
    subtitle: 'Sign in to keep your favourite games and get reminders before they start.',
    submit: 'Sign in',
    forgotPassword: 'Forgot your password?',
    noAccount: "Don't have an account?",
    register: 'Create one',
    resendConfirmation: 'Send a new confirmation link',
    confirmationSent: 'If the account needs a confirmation, a new link is on its way to your inbox.',
  },
  register: {
    title: 'Create your account',
    subtitle: 'Save the games you care about and never miss a kick-off.',
    submit: 'Create account',
    hasAccount: 'Already have an account?',
    signIn: 'Sign in',
    created: {
      title: 'Your account is ready',
      body: 'Sign in with your e-mail address and password.',
    },
    confirmEmail: {
      title: 'Check your inbox',
      body: 'We sent a confirmation link to {{email}}. Confirm your address, then sign in.',
    },
  },
  forgotPassword: {
    title: 'Reset your password',
    subtitle: 'Enter the e-mail address of your account and we will send you a link to set a new password.',
    submit: 'Send the link',
    sent: {
      title: 'Check your inbox',
      body: 'If an account uses this address, a link to reset the password is on its way. It is valid for one hour and opens in your browser.',
    },
    backToSignIn: 'Back to sign-in',
  },
} as const
