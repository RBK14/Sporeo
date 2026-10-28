import { Stack } from 'expo-router'

// The sign-in, sign-up and password reset screens, presented together as one modal (see the root layout). Every
// screen renders its own AuthScreenLayout.
export default function AuthLayout() {
  return <Stack screenOptions={{ headerShown: false }} />
}
