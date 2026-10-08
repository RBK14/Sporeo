import { Box } from '@mui/material'

import { DashboardPage } from '@/features/dashboard/pages/DashboardPage'

const App = () => (
  <Box component="main" sx={{ minHeight: '100vh', bgcolor: 'background.default', p: 3 }}>
    <DashboardPage />
  </Box>
)

export default App
