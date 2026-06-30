import { Component, signal, OnInit, inject } from '@angular/core';
import { ProductService } from './product.service';
import { FormsModule } from '@angular/forms';
import { Product } from './product.model';
import { ReviewService } from './review.service';
import { Review } from './review.model';
import Keycloak from 'keycloak-js';
import { AiService } from './ai.service';

@Component({
  selector: 'app-root',
  imports: [FormsModule],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App implements OnInit {

  // auth
  isLoggedIn = false;
  username = '';
  private keycloak = inject(Keycloak);

  // products
  name = '';
  products = signal<Product[]>([]);
  avgRatings = signal<{ [productId: number]: number }>({});

  // reviews
  productId!: number;
  rating: number = 5;
  text: string = '';
  reviews = signal<Review[]>([]);

  //ai
  aiPrompt = signal<string>('');
  aiResponse = signal<string>('');  

  constructor(
    private productService: ProductService,
    private reviewService: ReviewService,
    private ai: AiService
  ) {}

  async ngOnInit() {
    this.isLoggedIn = this.keycloak.authenticated ?? false;
    if (this.isLoggedIn) {
      await this.keycloak.loadUserProfile();
      this.username = this.keycloak.profile?.firstName
                   ?? this.keycloak.profile?.username
                   ?? '';
    }
    this.loadProducts();
    this.loadReviews();
  }

  login() { this.keycloak.login(); }
  logout() { this.keycloak.logout({ redirectUri: window.location.origin }); }
  register() { this.keycloak.register(); }

  loadProducts() {
    this.productService.getProducts().subscribe({
      next: res => {
        this.products.set(res);
        res.forEach(p => this.loadAvgRating(p.id));
      },
      error: () => console.log("errore")
    });
  }

  add() {
    const product = { name: this.name };
    this.productService.addProduct(product).subscribe({
      next: () => { this.loadProducts(); console.log("aggiunto"); },
      error: () => console.log("errore")
    });
  }

  loadReviews() {
    this.reviewService.getAll().subscribe({
      next: res => { this.reviews.set(res); console.log(res); },
      error: () => console.log("errore caricamento reviews")
    });
  }

  addReview() {
    const review: Review = {
      productId: this.productId,
      rating: this.rating,
      text: this.text
    };
    this.reviewService.add(review).subscribe({
      next: () => {
        this.loadReviews();
        this.text = '';
        // aspetta che il consumer elabori l'evento prima di ricaricare la media
        setTimeout(() => this.loadAvgRating(this.productId), 1000);
      },
      error: () => console.log("errore aggiunta review")
    });
  }

  loadAvgRating(productId: number) {
    this.productService.getAvgRating(productId).subscribe({
      next: avg => {
        this.avgRatings.update(current => ({ ...current, [productId]: avg }));
      },
      error: () => console.log("nessuna media disponibile per il prodotto", productId)
    });
  }

  askAi() {
    if (!this.aiPrompt().trim()) return;

    this.ai.ask(this.aiPrompt()).subscribe({
      next: res => this.aiResponse.set(res.response),
      error: () => this.aiResponse.set("Errore nella richiesta AI")
    });
  }
}