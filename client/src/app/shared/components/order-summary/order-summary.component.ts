import { Component, inject, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatFormField, MatInput, MatLabel } from '@angular/material/input';
import { Router, RouterLink } from '@angular/router';
import { CartService } from '../../../core/services/cart.service';
import { CurrencyPipe, Location } from '@angular/common';
import { StripeService } from '../../../core/services/stripe.service';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { firstValueFrom } from 'rxjs';
import { MatIcon } from '@angular/material/icon';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-order-summary',
  imports: [
    MatButton,
    MatFormField,
    MatLabel,
    RouterLink,
    MatInput,
    CurrencyPipe,
    MatIcon,
    FormsModule
],
  templateUrl: './order-summary.component.html',
  styleUrl: './order-summary.component.scss',
})
export class OrderSummaryComponent {

  cartService = inject(CartService);
  private router = inject(Router);
  private stripeService = inject(StripeService);
  private snackbar = inject(SnackbarService);
  protected location = inject(Location);
  protected loading = signal(false);

  // Lié au champ de saisie du code promo (ngModel)
  code?: string;

  protected async onCheckout() {
    this.loading.set(true);
    try {
      await this.router.navigateByUrl('/checkout');
    } finally {
      this.loading.set(false);
    }
  }

  async applyCouponCode() {
    const code = this.code?.trim();
    if (!code) return;

    try {
      const coupon = await firstValueFrom(this.cartService.applyDiscount(code));
      const cart = this.cartService.cart();

      if (cart) {
        // Copie du panier avec le coupon : le signal n'est modifié qu'après la réponse du serveur
        await this.cartService.setCart({ ...cart, coupon });
        this.code = '';

        // Au checkout, le PaymentIntent Stripe doit refléter le nouveau montant
        if (this.location.path() === '/checkout') {
          await this.stripeService.createOrUpdatePaymentIntent();
        }
      }
    } catch (error) {
      console.error('Coupon error:', error);
      this.snackbar.error('Invalid or expired coupon code');
    }
  }

  async removeCouponCode() {
    const cart = this.cartService.cart();
    if (!cart?.coupon) return;

    try {
      await this.cartService.setCart({ ...cart, coupon: undefined });

      if (this.location.path() === '/checkout') {
        await this.stripeService.createOrUpdatePaymentIntent();
      }
    } catch (error) {
      console.error('Remove coupon error:', error);
      this.snackbar.error('Unable to remove the coupon');
    }
  }

}
