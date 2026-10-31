import { alpha, type Theme } from '@mui/material/styles'

// A contained button that stands out on the brand background: white with brand-coloured text.
export const whiteButtonSx = (theme: Theme) => ({
  bgcolor: theme.palette.common.white,
  color: theme.palette.primary.dark,
  fontWeight: theme.typography.fontWeightBold,
  '&:hover': { bgcolor: alpha(theme.palette.common.white, 0.9) },
})
