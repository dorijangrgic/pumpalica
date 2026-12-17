import { Routes } from '@angular/router';
import { authGuard, groupGuard, guestGuard } from '@core/auth/auth.guards';
import { Shell } from '@shared/layout/shell/shell';

// Paths are Croatian because they show in links from e-mails (the API builds /pozivnica, /potvrda-emaila, /nova-lozinka).
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'danas' },

  // Public
  {
    path: 'prijava',
    canActivate: [guestGuard],
    title: 'Prijava · Pumpalica',
    loadComponent: () => import('@features/auth/login/login').then((m) => m.Login),
  },
  {
    path: 'registracija',
    canActivate: [guestGuard],
    title: 'Registracija · Pumpalica',
    loadComponent: () => import('@features/auth/register/register').then((m) => m.Register),
  },
  {
    path: 'zaboravljena-lozinka',
    title: 'Nova lozinka · Pumpalica',
    loadComponent: () =>
      import('@features/auth/forgot-password/forgot-password').then((m) => m.ForgotPassword),
  },
  {
    path: 'nova-lozinka',
    title: 'Nova lozinka · Pumpalica',
    loadComponent: () =>
      import('@features/auth/reset-password/reset-password').then((m) => m.ResetPassword),
  },
  {
    path: 'potvrda-emaila',
    title: 'Potvrda e-maila · Pumpalica',
    loadComponent: () =>
      import('@features/auth/confirm-email/confirm-email').then((m) => m.ConfirmEmail),
  },
  {
    path: 'pozivnica/:token',
    title: 'Pozivnica · Pumpalica',
    loadComponent: () =>
      import('@features/auth/invitation/invitation').then((m) => m.InvitationPage),
  },

  // Signed in
  {
    path: '',
    canActivate: [authGuard],
    children: [
      {
        path: 'dobrodosli',
        title: 'Dobrodošli · Pumpalica',
        data: { welcome: true },
        loadComponent: () =>
          import('@features/onboarding/new-group/new-group').then((m) => m.NewGroup),
      },
      {
        path: 'grupa/nova',
        title: 'Nova grupa · Pumpalica',
        loadComponent: () =>
          import('@features/onboarding/new-group/new-group').then((m) => m.NewGroup),
      },
      {
        path: 'profil',
        title: 'Profil · Pumpalica',
        loadComponent: () => import('@features/profile/profile').then((m) => m.Profile),
      },
      {
        path: '',
        canActivate: [groupGuard],
        children: [
          // Full-screen flows without the bottom navigation
          {
            path: 'snimanje/:challengeId',
            title: 'Snimanje · Pumpalica',
            loadComponent: () => import('@features/record/record').then((m) => m.RecordVideo),
          },
          {
            path: 'plan',
            title: 'Novi tjedan · Pumpalica',
            loadComponent: () => import('@features/plan/plan').then((m) => m.Plan),
          },
          {
            path: 'plan/:weekId',
            title: 'Uredi tjedan · Pumpalica',
            loadComponent: () => import('@features/plan/plan').then((m) => m.Plan),
          },
          {
            path: 'tjedan/:weekId/rezultati',
            title: 'Rezultati · Pumpalica',
            loadComponent: () => import('@features/results/results').then((m) => m.Results),
          },
          {
            path: '',
            component: Shell,
            children: [
              {
                path: 'danas',
                title: 'Danas · Pumpalica',
                loadComponent: () => import('@features/today/today').then((m) => m.Today),
              },
              {
                path: 'ocijeni',
                title: 'Ocijeni · Pumpalica',
                loadComponent: () => import('@features/review/review').then((m) => m.Review),
              },
              {
                path: 'poredak',
                title: 'Poredak · Pumpalica',
                loadComponent: () =>
                  import('@features/leaderboard/leaderboard').then((m) => m.Leaderboard),
              },
              {
                path: 'grupa',
                title: 'Grupa · Pumpalica',
                loadComponent: () => import('@features/group/group').then((m) => m.Group),
              },
            ],
          },
        ],
      },
    ],
  },

  { path: '**', redirectTo: 'danas' },
];
