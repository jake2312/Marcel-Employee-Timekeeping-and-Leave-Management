import { Component } from '@angular/core';
import { AuthService } from '../core/services/auth.service';

interface NavItem {
  label: string;
  icon: string;
  route: string;
  roles: string[];
}

@Component({
  selector: 'app-layout',
  standalone: false,
  templateUrl: './layout.html',
  styleUrl: './layout.scss'
})
export class Layout {
  protected readonly navItems: NavItem[] = [
    { label: 'Dashboard', icon: 'dashboard', route: '/dashboard', roles: ['Employee', 'Supervisor', 'HR', 'Admin'] },
    { label: 'Timekeeping', icon: 'schedule', route: '/timekeeping', roles: ['Employee', 'Supervisor', 'HR', 'Admin'] },
    { label: 'Leave', icon: 'event_available', route: '/leave', roles: ['Employee', 'Supervisor', 'HR', 'Admin'] },
    { label: 'Reports', icon: 'assessment', route: '/reports', roles: ['Supervisor', 'HR', 'Admin'] },
    { label: 'Admin', icon: 'admin_panel_settings', route: '/admin', roles: ['HR', 'Admin'] }
  ];

  protected sidenavOpened = true;

  constructor(private readonly authService: AuthService) {}

  protected get profile$() {
    return this.authService.profile$;
  }

  protected canAccess(item: NavItem): boolean {
    return this.authService.hasAnyRole(item.roles);
  }

  protected logout(): void {
    this.authService.logout();
  }
}
