import { inject, Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { HttpClient, httpResource } from '@angular/common/http';
import { Order, OrderToCreate } from '../shared/models/order.model';

@Injectable({
  providedIn: 'root',
})
export class OrderService {

  private http = inject(HttpClient);
  baseUrl = environment.apiUrl;

  createOrder(orderToCreate: OrderToCreate) {
    return this.http.post<Order>(`${this.baseUrl}orders`, orderToCreate);
  }

  readonly ordersResource = httpResource<Order[]>(() => `${this.baseUrl}orders`);
}
