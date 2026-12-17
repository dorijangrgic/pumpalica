import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '@core/auth/auth.service';
import { CurrentGroupService } from '@core/group/current-group.service';

/** Signed-in users only; loads the profile on the first visit. */
export const authGuard: CanActivateFn = async (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (!auth.isLoggedIn()) {
    return router.createUrlTree(['/prijava'], { queryParams: { povratak: state.url } });
  }
  if (!auth.profile()) {
    try {
      await auth.loadProfile();
    } catch {
      return auth.isLoggedIn() ? true : router.createUrlTree(['/prijava']);
    }
  }
  return true;
};

/** Login and registration pages: a signed-in user goes straight to the app. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isLoggedIn() ? inject(Router).createUrlTree(['/danas']) : true;
};

/** Screens that need a group: without one the user is sent to create or join one. */
export const groupGuard: CanActivateFn = async (route) => {
  const groups = inject(CurrentGroupService);
  const router = inject(Router); // inject() only works before the first await
  await groups.ensureLoaded();

  // Links from push notifications carry ?grupa=<id>: show that group.
  const linked = Number(route.queryParamMap.get('grupa'));
  if (linked && groups.groups().some((g) => g.id === linked)) {
    groups.select(linked);
  }
  return groups.current() ? true : router.createUrlTree(['/dobrodosli']);
};
