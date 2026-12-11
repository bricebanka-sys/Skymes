import { CurrencyPipe, DatePipe, NgClass, TitleCasePipe } from '@angular/common';
import { Component, effect, inject, input, OnInit } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatCard, MatCardHeader, MatCardContent, MatCardActions } from '@angular/material/card';
import { MatChip } from '@angular/material/chips';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { environment } from '../../../../environments/environment';
import { httpResource } from '@angular/common/http';
import { Order } from '../../../shared/models/order.model';
import { SnackbarService } from '../../../core/services/snackbar.service';
import { SplitCamelCasePipe } from '../../../shared/pipes/split-camel-case-pipe';
import { AccountService } from '../../../core/services/account.service';
import { OrderService } from '../../../services/order.service';
import { AdminService } from '../../../core/services/admin.service';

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
export class OrderDetailedComponent implements OnInit {

  private baseUrl = environment.apiUrl;
  private snackbar = inject(SnackbarService);
  private readonly orderService = inject(OrderService);
  private readonly adminService = inject(AdminService);
  private readonly accountService = inject(AccountService);
  private readonly activatedRoute = inject(ActivatedRoute);
  private readonly router = inject(Router);

  private hasNotifiedSuccess = false;
  id = input<string>();

  order?: Order;
  buttonText = this.accountService.isAdmin() ? 'Back to admin' : 'Back to orders';

  ngOnInit(): void {
    this.loadOrder();
  }

  loadOrder(): void {
    const id = this.activatedRoute.snapshot.paramMap.get('id');
    if (!id) return;

    const loadOrderData = this.accountService.isAdmin()
      ? this.adminService.getOrder(+id)
      : this.orderService.getOrderDetailed(+id);

    loadOrderData.subscribe({
      next: order => this.order = order
    });
  }

  onReturnClick(): void {
    if (this.accountService.isAdmin()) {
      this.router.navigateByUrl('/admin');
    } else {
      this.router.navigateByUrl('/orders');
    }
  }

  orderResource = httpResource<Order>(() => this.id() 
  ? `${this.baseUrl}orders/${this.id()}` : undefined)

  constructor() {
    effect(() => {
      const order = this.orderResource.value();
      if (order && order.status === 'Payment Received' && !this.hasNotifiedSuccess) {
        this.hasNotifiedSuccess = true;
      }
    });
  }

}

