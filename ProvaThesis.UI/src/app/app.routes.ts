import { Routes } from '@angular/router';
import { authGuard } from './guards/auth.guard';
import { guestGuard } from './guards/guest.guard';
import { DashboardLayout } from './shared/dashboard-layout/dashboard-layout';
import { Login } from './pages/login/login';
import { Register } from './pages/register/register';
import { Dashboard } from './pages/dashboard/dashboard';
import { Projects } from './pages/projects/projects';
import { ProjectDetails } from './pages/project-details/project-details';
import { CreateProject } from './pages/create-project/create-project';
import { Analytics } from './pages/analytics/analytics';
import { Profile } from './pages/profile/profile';

export const routes: Routes = [
  { path: 'login', component: Login, canActivate: [guestGuard] },
  { path: 'register', component: Register, canActivate: [guestGuard] },
  {
    path: '',
    component: DashboardLayout,
    canActivate: [authGuard],
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
      { path: 'dashboard', component: Dashboard },
      { path: 'projects', component: Projects },
      { path: 'projects/new', component: CreateProject },
      { path: 'projects/:id/edit', component: CreateProject },
      { path: 'projects/:id', component: ProjectDetails },
      { path: 'analytics', component: Analytics },
      { path: 'profile', component: Profile },
    ],
  },
  { path: '**', redirectTo: 'login' },
];
