import { Component, inject } from '@angular/core';
import { OrderService } from '../services/order.service';
import { CurrencyPipe, DatePipe, NgClass,  } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatChip } from '@angular/material/chips';
import { SplitCamelCasePipe } from '../shared/pipes/split-camel-case-pipe';

@Component({
  selector: 'app-orders',
  imports: [
    CurrencyPipe,
    RouterLink,
    MatChip,
    DatePipe,
    NgClass,
    SplitCamelCasePipe
],
  templateUrl: './orders.component.html',
  styleUrl: './orders.component.scss',
})
export class OrdersComponent {

  protected orderService = inject(OrderService);
}
