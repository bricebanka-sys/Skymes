import { CurrencyPipe, DatePipe, NgClass, TitleCasePipe } from '@angular/common';
import { Component, effect, inject, input } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatCard, MatCardHeader, MatCardContent, MatCardActions } from '@angular/material/card';
import { MatChip } from '@angular/material/chips';
import { RouterLink } from '@angular/router';
import { environment } from '../../../../environments/environment';
import { httpResource } from '@angular/common/http';
import { Order } from '../../../shared/models/order.model';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { SplitCamelCasePipe } from '../../../shared/pipes/split-camel-case-pipe';

@Component({
  selector: 'app-order-detailed',
  imports: [
    CurrencyPipe,
    DatePipe,
    NgClass,
    RouterLink,
    MatCard,
    MatChip,
    MatButton,
    MatCardHeader,
    MatCardContent,
    MatCardActions,
    TitleCasePipe,
    SplitCamelCasePipe
],
  templateUrl: './order-detailed.component.html',
  styleUrl: './order-detailed.component.scss',
})
export class OrderDetailedComponent {

  private baseUrl = environment.apiUrl;
  private snackbar = inject(SnackbarService);
  private hasNotifiedSuccess = false;
  id = input<string>();

  orderResource = httpResource<Order>(() => this.id() 
  ? `${this.baseUrl}orders/${this.id()}` : undefined)

  constructor() {
    effect(() => {
      const order = this.orderResource.value();
      if (order && order.status === 'Payment Received' && !this.hasNotifiedSuccess) {
        this.hasNotifiedSuccess = true;
        this.snackbar.success('Payment successful');
      }
    });
  }
}

