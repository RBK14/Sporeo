import { Stack } from 'expo-router'

// List (index) and map share the filters through route params. Switching views replaces the
// screen without animation; each screen renders the shared FixturesHeader itself.
export default function EventsLayout() {
  return <Stack screenOptions={{ headerShown: false, animation: 'none' }} />
}
