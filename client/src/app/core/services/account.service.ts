  import { computed, inject, Injectable } from '@angular/core';
  import { environment } from '../../../environments/environment';
  import { HttpClient, HttpParams, httpResource } from '@angular/common/http';
  import { Address, User } from '../../shared/models/user.model';
  import { tap } from 'rxjs';

  @Injectable({
    providedIn: 'root',
  })
  export class AccountService {

    private baseUrl = environment.apiUrl;
    private http = inject(HttpClient);


    // Ressource HTTP pour récupérer l'état de l'utilisateur connecté au démarrage
    userResource = httpResource<User>(() => ({
      url: `${this.baseUrl}account/user-info`,
      withCredentials: true
    }));

    // Signal calculé en lecture seule pour simplifier l'accès à l'utilisateur actuel
    currentUser = computed(() => this.userResource.hasValue() ? this.userResource.value() : null);

    isAdmin = computed(() => {
      const roles = this.currentUser()?.roles;
      if (!roles) return false;
      return Array.isArray(roles) ? roles.includes('Admin') : roles === 'Admin';
    });

    public getUserInfo() {
      return this.http.get<User>(`${this.baseUrl}account/user-info`, {
        withCredentials: true
      }).pipe(
        tap(user => {
          // 204 => body null : ne pas écraser la ressource avec une valeur vide
          if (user) this.userResource.set(user);
        })
      );
    }

    public login(values: any) {
      let params = new HttpParams().append('useCookies', 'true');
      
      return this.http.post<User>(`${this.baseUrl}login`, values, {params, withCredentials: true});
    }

    // Méthode d'enregistrement (les utilisateurs anonymes n'ont pas besoin de credentials spécifiques)
    public register(values: any) {
      return this.http.post(`${this.baseUrl}account/register`, values, {
        withCredentials: true
      });
    }

    // Méthode de déconnexion (nécessite withCredentials pour purger le cookie côté serveur/navigateur)
    public logout() {
      return this.http.post(`${this.baseUrl}account/logout`, {}, {
        withCredentials: true
      }).pipe(
        tap(() => this.userResource.set(undefined))
      );
    }

    // Méthode de mise à jour de l'adresse de livraison
    public updateAddress(address: Address) {
      return this.http.post<Address>(`${this.baseUrl}account/address`, address).pipe(
        tap(() => {
          this.userResource.update(user => {
            if (user) user.address = address;
            return user;
          });
        })
      );
    }
  }


