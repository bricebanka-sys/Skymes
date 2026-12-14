import { inject } from '@angular/core';
import { CanActivateFn, RedirectCommand, Router } from '@angular/router';
import { AccountService } from '../../app/core/services/account.service';
import { toObservable } from '@angular/core/rxjs-interop';
import { catchError, filter, firstValueFrom, of } from 'rxjs';

export const authGuard: CanActivateFn = async (route, state) => {

  const accountService = inject(AccountService);
  const router = inject(Router);

  // Attend que le chargement de userResource soit terminé si nécessaire
  const isLoading$ = toObservable(accountService.userResource.isLoading);
  await firstValueFrom(isLoading$.pipe(filter((isLoading) => !isLoading)));

  if (!accountService.currentUser()) {
    // Vérification serveur avant de rediriger : évite un faux négatif si userResource n'est pas encore à jour
    const user = await firstValueFrom(
      accountService.getUserInfo().pipe(catchError(() => of(null)))
    );

    if (!user) {
      return new RedirectCommand(router.parseUrl('/account/login'), {
        state: {
          attemptedUrl: state.url
        }
      });
    }
  }
  return true;
};
