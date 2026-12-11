import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AccountService } from '../../../../app/core/services/account.service';
import { SnackbarService } from '../../../../app/core/services/snackbar.service';
import { map, of, catchError } from 'rxjs';

export const adminGuard: CanActivateFn = (route, state) => {
  const accountService = inject(AccountService);
  const router = inject(Router);
  const snackbar = inject(SnackbarService);

 const check = (): boolean => {
    if (accountService.isAdmin()) return true;

    snackbar.error('Nope');
    router.navigate(['/shop']);
    return false;
  };

  // Utilisateur déjà chargé : vérification immédiate
  if (accountService.currentUser()) return check();

  // Sinon, on attend le chargement avant de décider
  return accountService.getUserInfo().pipe(
    map(() => check()),
    catchError(() => of(check()))
  );
};
