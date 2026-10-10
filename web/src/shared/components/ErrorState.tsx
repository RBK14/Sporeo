import { type ReactNode } from 'react'
import { Alert, AlertTitle } from '@mui/material'

interface ErrorStateProps {
  title: string
  message: string
  // Ways out of the error, e.g. a retry button.
  action?: ReactNode
}

export const ErrorState = ({ title, message, action }: ErrorStateProps) => (
  <Alert severity="error" variant="outlined" action={action} sx={{ borderRadius: 2 }}>
    <AlertTitle>{title}</AlertTitle>
    {message}
  </Alert>
)
