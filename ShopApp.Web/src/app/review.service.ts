import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Review } from './review.model';
import { environment } from '../environments/environment';

@Injectable({ providedIn: 'root' })
export class ReviewService {

  private api = environment.apiUrl + '/reviews';

  constructor(private http: HttpClient) {}

  getAll(): Observable<Review[]> {
    return this.http.get<Review[]>(this.api);
  }

  add(review: Review): Observable<any> {
    return this.http.post(this.api, review);
  }
}