import { useTranslation } from 'react-i18next'
import { ToggleButton, ToggleButtonGroup } from '@mui/material'
import { alpha } from '@mui/material/styles'

import { LANGUAGES } from '@/shared/i18n'

// EN / PL on the brand background; the choice is kept for the next visit (see shared/i18n).
export const LanguageSwitcher = () => {
  const { t, i18n } = useTranslation()

  return (
    <ToggleButtonGroup
      exclusive
      size="small"
      value={i18n.language}
      onChange={(_, language: string | null) => {
        // Clicking the active language deselects it – keep it instead.
        if (language) {
          void i18n.changeLanguage(language)
        }
      }}
      aria-label={t('layout.language')}
    >
      {LANGUAGES.map(({ code, label }) => (
        <ToggleButton
          key={code}
          value={code}
          lang={code}
          aria-label={label}
          sx={(theme) => ({
            px: 1.25,
            py: 0.25,
            fontWeight: 'fontWeightBold',
            color: 'common.white',
            borderColor: alpha(theme.palette.common.white, 0.5),
            '&.Mui-selected, &.Mui-selected:hover': {
              color: 'primary.dark',
              bgcolor: 'common.white',
            },
            '&:hover': { bgcolor: alpha(theme.palette.common.white, 0.15) },
          })}
        >
          {code.toUpperCase()}
        </ToggleButton>
      ))}
    </ToggleButtonGroup>
  )
}
