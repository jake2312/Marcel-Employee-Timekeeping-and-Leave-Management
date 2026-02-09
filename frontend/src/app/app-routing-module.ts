import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { Layout } from './layout/layout';
import { AuthGuard } from './core/guards/auth.guard';
import { RoleGuard } from './core/guards/role.guard';

const routes: Routes = [
  {
    path: 'login',
    loadChildren: () => import('./features/auth/auth-module').then((m) => m.AuthModule)
  },
  {
    path: '',
    component: Layout,
    canActivate: [AuthGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'dashboard'
      },
      {
        path: 'dashboard',
        canActivate: [RoleGuard],
        data: { roles: ['Employee', 'Supervisor', 'HR', 'Admin'] },
        loadChildren: () => import('./features/dashboard/dashboard-module').then((m) => m.DashboardModule)
      },
      {
        path: 'timekeeping',
        canActivate: [RoleGuard],
        data: { roles: ['Employee', 'Supervisor', 'HR', 'Admin'] },
        loadChildren: () => import('./features/timekeeping/timekeeping-module').then((m) => m.TimekeepingModule)
      },
      {
        path: 'leave',
        canActivate: [RoleGuard],
        data: { roles: ['Employee', 'Supervisor', 'HR', 'Admin'] },
        loadChildren: () => import('./features/leave/leave-module').then((m) => m.LeaveModule)
      },
      {
        path: 'reports',
        canActivate: [RoleGuard],
        data: { roles: ['Supervisor', 'HR', 'Admin'] },
        loadChildren: () => import('./features/reports/reports-module').then((m) => m.ReportsModule)
      },
      {
        path: 'admin',
        canActivate: [RoleGuard],
        data: { roles: ['HR', 'Admin'] },
        loadChildren: () => import('./features/admin/admin-module').then((m) => m.AdminModule)
      }
    ]
  },
  {
    path: '**',
    redirectTo: ''
  }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule {}
