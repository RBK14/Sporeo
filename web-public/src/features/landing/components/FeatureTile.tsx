import { Box, Paper, Typography } from '@mui/material'
import { type SvgIconComponent } from '@mui/icons-material'

interface FeatureTileProps {
  icon: SvgIconComponent
  title: string
  description: string
  // Which slice of the brand gradient fills the top half: 0 (dark blue) to 1 (light blue).
  tone: number
}

// Top half: a large icon on the brand gradient; bottom half: the title and the description. The tiles take
// consecutive slices of one gradient, so side by side they form a continuous band.
export const FeatureTile = ({ icon: Icon, title, description, tone }: FeatureTileProps) => (
  <Paper
    elevation={0}
    sx={{ display: 'grid', gridTemplateRows: '1fr 1fr', height: '100%', borderRadius: 3, overflow: 'hidden' }}
  >
    <Box
      sx={(theme) => ({
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        backgroundImage: `linear-gradient(90deg, ${theme.palette.brand.dark}, ${theme.palette.brand.main}, ${theme.palette.brand.light})`,
        backgroundSize: '300% 100%',
        backgroundPosition: `${tone * 100}% 0`,
        color: 'common.white',
      })}
    >
      <Icon sx={{ fontSize: 64 }} />
    </Box>
    <Box sx={{ p: 3 }}>
      <Typography variant="subtitle1" component="h2" sx={{ fontWeight: 'fontWeightBold', mb: 0.5 }}>
        {title}
      </Typography>
      <Typography variant="body2" sx={{ color: 'text.secondary' }}>
        {description}
      </Typography>
    </Box>
  </Paper>
)
