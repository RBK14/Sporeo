import { RouterProvider } from '@tanstack/react-router'

import { router } from '@/app/router'
import { NotificationSnackbar } from '@/shared/components/NotificationSnackbar'

const App = () => (
  <>
    <RouterProvider router={router} />
    <NotificationSnackbar />
  </>
)

export default App
