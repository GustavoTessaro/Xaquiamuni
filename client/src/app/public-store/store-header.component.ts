import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  HostListener,
  OnInit,
  ViewChild,
  inject,
  signal,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  ActivatedRoute,
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
} from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { StoreCustomerSession } from './store-customer-session.service';
import { CarrinhoService } from './carrinho.service';
import { CategoriaCatalogoPublico, CatalogoPublicoService } from './catalogo-publico.service';
import { StorefrontContext } from './storefront-context';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, NgTemplateOutlet, RouterLink, RouterLinkActive],
  selector: 'app-store-header',
  styleUrl: './store-header.component.css',
  templateUrl: './store-header.component.html',
})
export class StoreHeaderComponent implements OnInit {
  protected readonly contexto = inject(StorefrontContext);
  protected readonly categories = signal<CategoriaCatalogoPublico[]>([]);
  protected readonly categoryError = signal('');
  protected readonly categoriesLoading = signal(false);
  protected readonly selectedCategory = signal<string | null>(null);
  protected readonly conta = this.contexto.preview ? null : inject(StoreCustomerSession);
  protected readonly searchTerm = signal('');
  protected readonly quantidadeCarrinho = this.contexto.preview ? () => 0 : inject(CarrinhoService).quantidadeTotal;

  private readonly catalogService = inject(CatalogoPublicoService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  @ViewChild('categoryMenu') private categoryMenuElement?: ElementRef<HTMLDetailsElement>;
  @ViewChild('mobileNav') private mobileNav?: ElementRef<HTMLDetailsElement>;
  @ViewChild('mobileCategories') private mobileCategories?: ElementRef<HTMLDetailsElement>;

  ngOnInit(): void {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(() => this.closeNavigation());

    this.route.queryParamMap
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((params) => {
        this.searchTerm.set(params.get('busca') ?? '');
        this.selectedCategory.set(params.get('categoriaId'));
      });

    this.loadCategories();
  }

  protected refreshOpenCategories(menu: HTMLDetailsElement): void {
    if (menu.open) this.loadCategories();
  }

  protected loadCategories(): void {
    if (this.categoriesLoading()) return;
    this.categoriesLoading.set(true);
    this.categoryError.set('');
    this.catalogService
      .listarCategorias()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (categories) => {
          this.categories.set(categories);
          this.categoriesLoading.set(false);
        },
        error: () => {
          this.categoryError.set('Não foi possível carregar as categorias agora.');
          this.categoriesLoading.set(false);
        },
      });
  }

  protected closeNavigation(): void {
    if (this.categoryMenuElement) {
      this.categoryMenuElement.nativeElement.open = false;
    }
    if (this.mobileNav) {
      this.mobileNav.nativeElement.open = false;
    }
    if (this.mobileCategories) {
      this.mobileCategories.nativeElement.open = false;
    }
  }

  @HostListener('document:click', ['$event'])
  protected closeNavigationOnOutsideClick(event: MouseEvent): void {
    const target = event.target;
    if (!(target instanceof Node)) {
      return;
    }

    if (!this.categoryMenuElement?.nativeElement.contains(target)) {
      if (this.categoryMenuElement) {
        this.categoryMenuElement.nativeElement.open = false;
      }
    }

    if (!this.mobileNav?.nativeElement.contains(target)) {
      if (this.mobileNav) {
        this.mobileNav.nativeElement.open = false;
      }
      if (this.mobileCategories) {
        this.mobileCategories.nativeElement.open = false;
      }
    }
  }

  @HostListener('document:keydown', ['$event'])
  protected closeNavigationOnEscape(event: KeyboardEvent): void {
    if (event.key !== 'Escape') {
      return;
    }

    const closeCategoryMenu = this.categoryMenuElement?.nativeElement.open ?? false;
    const closeMobileMenu = this.mobileNav?.nativeElement.open ?? false;
    if (!closeCategoryMenu && !closeMobileMenu) {
      return;
    }

    event.preventDefault();
    if (closeCategoryMenu) {
      this.closeNavigation();
      this.categoryMenuElement?.nativeElement.querySelector('summary')?.focus();
    } else if (this.mobileCategories?.nativeElement.open) {
      this.mobileCategories.nativeElement.open = false;
      this.mobileCategories.nativeElement.querySelector('summary')?.focus();
    } else {
      this.closeNavigation();
      this.mobileNav?.nativeElement.querySelector('summary')?.focus();
    }
  }

  protected search(): void {
    const categoryId = this.route.snapshot.queryParamMap.get('categoriaId');
    void this.router.navigate(this.contexto.link('produtos'), {
      queryParams: {
        busca: this.searchTerm().trim() || null,
        categoriaId: categoryId,
      },
    });
  }
}
