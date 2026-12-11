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

  getOrderDetailed(id: number) {
    return this.http.get<Order>(`${this.baseUrl}orders/${id}`);
  }

  readonly ordersResource = httpResource<Order[]>(() => `${this.baseUrl}orders`);
}
