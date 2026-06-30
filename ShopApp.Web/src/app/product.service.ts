import { Injectable } from '@angular/core';  
import { HttpClient } from '@angular/common/http';  
import { Observable } from 'rxjs';  
import { Product } from './product.model';
import { environment } from '../environments/environment';

@Injectable({ providedIn: 'root' })  
export class ProductService {  
  constructor(private http: HttpClient) {}  

  private api = environment.apiUrl + '/products';

  getProducts(): Observable<Product[]> {  
    return this.http.get<Product[]>(this.api);  
  }

  addProduct(data : any){
    return this.http.post<Product>(this.api, data);
  }

  getAvgRating(productId: number): Observable<number> {
    return this.http.get<number>(`${this.api}/${productId}/avg-rating`);
  }
}  