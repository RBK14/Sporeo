import { Alert, AlertTitle } from '@mui/material'

interface ErrorStateProps {
  title: string
  message: string
}

export const ErrorState = ({ title, message }: ErrorStateProps) => (
  <Alert severity="error" variant="outlined" sx={{ borderRadius: 2 }}>
    <AlertTitle>{title}</AlertTitle>
    {message}
  </Alert>
)
