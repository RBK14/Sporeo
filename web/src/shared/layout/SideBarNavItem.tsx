import { useTranslation } from 'react-i18next'
import { createLink, useMatchRoute } from '@tanstack/react-router'
import { ListItemButton, type ListItemButtonProps, ListItemIcon, ListItemText, Tooltip, alpha } from '@mui/material'

import { type NavItem } from './navItems'

const ListItemButtonAnchor = (props: ListItemButtonProps<'a'>) => <ListItemButton component="a" {...props} />

const ListItemButtonLink = createLink(ListItemButtonAnchor)

interface SideBarNavItemProps {
  item: NavItem
  isCollapsed: boolean
  onNavigate?: () => void
}

export const SideBarNavItem = ({ item: { to, labelKey, icon: Icon }, isCollapsed, onNavigate }: SideBarNavItemProps) => {
  const { t } = useTranslation()
  const matchRoute = useMatchRoute()

  // The dashboard lives at the root, so only an exact match may highlight it.
  const isActive = Boolean(matchRoute({ to, fuzzy: to !== '/' }))
  const label = t(labelKey)

  return (
    <Tooltip title={label} placement="right" disableHoverListener={!isCollapsed} disableFocusListener={!isCollapsed}>
      <ListItemButtonLink
        to={to}
        onClick={onNavigate}
        selected={isActive}
        aria-label={isCollapsed ? label : undefined}
        sx={(theme) => ({
          gap: 1.5,
          minHeight: 44,
          // Fixed horizontal padding keeps the icons in place while the sidebar collapses.
          px: '26px',
          color: alpha(theme.palette.common.white, 0.6),
          transition: theme.transitions.create(['background-color', 'color'], {
            duration: theme.transitions.duration.shortest,
          }),
          '&:hover': {
            bgcolor: alpha(theme.palette.common.white, 0.05),
            color: alpha(theme.palette.common.white, 0.9),
          },
          '&.Mui-selected, &.Mui-selected:hover': {
            bgcolor: alpha(theme.palette.brand.main, 0.16),
            color: theme.palette.brand.light,
            boxShadow: `inset 2px 0 0 ${theme.palette.brand.light}`,
          },
          '&.Mui-focusVisible': {
            bgcolor: alpha(theme.palette.common.white, 0.08),
          },
        })}
      >
        <ListItemIcon sx={{ minWidth: 0, color: 'inherit' }}>
          <Icon sx={{ fontSize: 20 }} />
        </ListItemIcon>
        {!isCollapsed && (
          <ListItemText
            primary={label}
            sx={{ my: 0 }}
            slotProps={{
              primary: {
                noWrap: true,
                // Line height matches the 20px icon so label and icon share the same vertical center.
                sx: { fontSize: '0.875rem', lineHeight: '20px', fontWeight: isActive ? 'fontWeightMedium' : 'fontWeightRegular' },
              },
            }}
          />
        )}
      </ListItemButtonLink>
    </Tooltip>
  )
}
