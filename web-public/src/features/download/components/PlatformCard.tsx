import { useTranslation } from 'react-i18next'
import { Card, CardActionArea, Chip, Stack, Typography } from '@mui/material'
import { type SvgIconComponent } from '@mui/icons-material'

interface PlatformCardProps {
  icon: SvgIconComponent
  name: string
  // Without a link the platform is shown as coming soon.
  href?: string
}

export const PlatformCard = ({ icon: Icon, name, href }: PlatformCardProps) => {
  const { t } = useTranslation()

  const content = (
    <Stack spacing={1.5} sx={{ alignItems: 'center', justifyContent: 'center', height: '100%', p: 4 }}>
      <Icon sx={{ fontSize: 72, color: href ? 'primary.main' : 'text.disabled' }} />
      <Typography variant="h6" component="h2" sx={{ fontWeight: 'fontWeightBold' }}>
        {name}
      </Typography>
      {!href && (
        <Chip
          size="small"
          label={t('download.comingSoon')}
          sx={{ fontWeight: 'fontWeightBold', bgcolor: 'secondary.light', color: 'secondary.dark' }}
        />
      )}
    </Stack>
  )

  return (
    <Card
      elevation={0}
      sx={{
        height: 220,
        borderRadius: 3,
        transition: (theme) => theme.transitions.create(['transform', 'box-shadow']),
        ...(href && { '&:hover, &:focus-within': { transform: 'translateY(-4px)', boxShadow: 8 } }),
      }}
    >
      {/* A plain link (a full page load): the APK is served by Caddy, not by the router. */}
      {href ? (
        <CardActionArea href={href} sx={{ height: '100%' }}>
          {content}
        </CardActionArea>
      ) : (
        content
      )}
    </Card>
  )
}
