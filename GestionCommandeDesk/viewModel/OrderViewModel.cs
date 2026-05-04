using GestionCommandeDesk.Commands;
using GestionCommandeDesk.model;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows; 
using System.Windows.Input;
using System.Windows.Threading;

namespace GestionCommandeDesk.ViewModel
{
    public class OrderViewModel : BaseViewModel
    {
        private NorthwindEntities db = new NorthwindEntities();

        //  COLLECTIONS 
        public ObservableCollection<Orders> OrdersList { get; set; }
        public ObservableCollection<Order_Details> OrderDetailsList { get; set; }
        public ObservableCollection<Products> ProductsList { get; set; }
        public ObservableCollection<Customers> CustomersList { get; set; }
        public ObservableCollection<Employees> EmployeesList { get; set; }
        public ObservableCollection<Shippers> ShippersList { get; set; }

        //  SELECTION 
        private Products selectedProduct;
        public Products SelectedProduct
        {
            get => selectedProduct;
            set
            {
                if (selectedProduct != value)
                {
                    selectedProduct = value;
                    OnPropertyChanged();

                    CommandManager.InvalidateRequerySuggested(); //  boutons pour rafraichir
                }
            }
        }

        private Orders selectedOrder;
        public Orders SelectedOrder
        {
            get => selectedOrder;
            set
            {
                selectedOrder = value;
                OnPropertyChanged();

                if (selectedOrder != null)
                {
                    CurrentOrder = new Orders
                    {
                        OrderID = selectedOrder.OrderID,
                        CustomerID = selectedOrder.CustomerID,
                        EmployeeID = selectedOrder.EmployeeID,
                        OrderDate = selectedOrder.OrderDate,
                        RequiredDate = selectedOrder.RequiredDate,
                        ShippedDate = selectedOrder.ShippedDate,
                        ShipVia = selectedOrder.ShipVia,
                        ShipName = selectedOrder.ShipName,
                        ShipCity = selectedOrder.ShipCity,
                        ShipAddress = selectedOrder.ShipAddress,
                        ShipCountry = selectedOrder.ShipCountry,
                        ShipPostalCode = selectedOrder.ShipPostalCode,
                        ShipRegion = selectedOrder.ShipRegion,
                        Freight = selectedOrder.Freight
                        
                    };
                    OnPropertyChanged(nameof(CurrentOrder));
                    CommandManager.InvalidateRequerySuggested();

                    OrderDetailsList = new ObservableCollection<Order_Details>(
                        selectedOrder.Order_Details.Select(d => new Order_Details
                        {
                            ProductID = d.ProductID,
                            Products = d.Products,       // garder la ref produit pour affichage
                            Quantity = d.Quantity,
                            UnitPrice = d.UnitPrice,
                            Discount = d.Discount
                        })
                    );
                    OnPropertyChanged(nameof(OrderDetailsList));
                    OnPropertyChanged(nameof(OrderTotal));
                  
                }
                CommandManager.InvalidateRequerySuggested();
            }
        }

        //  FORM 
        //public Orders CurrentOrder { get; set} = new Orders();
        private Orders currentOrder = new Orders();

        public Orders CurrentOrder
        {
            get => currentOrder;
            set
            {
                if (currentOrder != value)
                {
                    currentOrder = value;
                    OnPropertyChanged(nameof(CurrentOrder));

                    CommandManager.InvalidateRequerySuggested(); // important pour les boutons
                }
            }
        }
        public int Quantity { get; set; }

        //  recherche 
        private string searchText;
        public string SearchText
        {
            get => searchText;
            set { searchText = value; OnPropertyChanged(); }
        }

        //  commande 
        public ICommand AddProductCommand { get; set; }
        public ICommand SaveOrderCommand { get; set; }
        public ICommand DeleteOrderCommand { get; set; }
        public ICommand UpdateOrderCommand { get; set; }
        public ICommand SearchCommand { get; set; }
        public ICommand NewOrderCommand { get; set; }

        //  CONSTRUCTOR 
        public OrderViewModel()
        {
            LoadData();

            AddProductCommand = new RelayCommand(
                _ => AddProduct()
            );

            SaveOrderCommand = new RelayCommand(
                _ => SaveOrder(),
                _ => SelectedOrder == null && OrderDetailsList.Count() > 0
            );
            UpdateOrderCommand = new RelayCommand(
                _ => UpdateOrder(),
                _ => SelectedOrder != null && CurrentOrder.OrderID != 0
            );

            DeleteOrderCommand = new RelayCommand(
                _ => DeleteOrder(),
                _ => SelectedOrder != null && CurrentOrder.OrderID != 0
            );

            SearchCommand = new RelayCommand(_ => SearchOrders());

            NewOrderCommand = new RelayCommand(_ => NewOrder());

            FermerToastCommand = new RelayCommand(_ => FermerToast());
        }

        // debut code toast



        //  TOAST 
        private bool toastVisible;
    public bool ToastVisible
    {
        get => toastVisible;
        set { toastVisible = value; OnPropertyChanged(); }
    }

    private bool toastIsSuccess;
    public bool ToastIsSuccess
    {
        get => toastIsSuccess;
        set { toastIsSuccess = value; OnPropertyChanged(); }
    }

    private string toastMessage;
    public string ToastMessage
    {
        get => toastMessage;
        set { toastMessage = value; OnPropertyChanged(); }
    }

    // Timer pour fermeture automatique apres 3 secondes
    private DispatcherTimer _toastTimer;

    public ICommand FermerToastCommand { get; set; }

    void ShowToast(bool isSuccess, string message)
    {
        ToastIsSuccess = isSuccess;
        ToastMessage = message;
        ToastVisible = true;

        // Arreter le timer precedent si encore actif
        _toastTimer?.Stop();

        _toastTimer = new DispatcherTimer
        {
            Interval = System.TimeSpan.FromSeconds(3)
        };
        _toastTimer.Tick += (s, e) =>
        {
            FermerToast();
            _toastTimer.Stop();
        };
        _toastTimer.Start();
    }

    void FermerToast()
    {
        ToastVisible = false;
    }

    //fin code toast

   
        // Chargement des donnees 
        void LoadData()
        {
            // Include Order_Details + Products pour l'affichage
            var orders = db.Orders
                           .Include("Order_Details")
                           .Include("Order_Details.Products")
                           .ToList();

            OrdersList = new ObservableCollection<Orders>(orders);
            ProductsList = new ObservableCollection<Products>(db.Products.ToList());
            OrderDetailsList = new ObservableCollection<Order_Details>();
            CustomersList = new ObservableCollection<Customers>(db.Customers.ToList());
            EmployeesList = new ObservableCollection<Employees>(db.Employees.ToList());
            ShippersList = new ObservableCollection<Shippers>(db.Shippers.ToList());

            OnPropertyChanged(nameof(OrdersList));
            OnPropertyChanged(nameof(OrderDetailsList));
        }

        // nouvelle commande
        void NewOrder()
        {
            SelectedOrder = null;
            CurrentOrder = new Orders();
            OrderDetailsList = new ObservableCollection<Order_Details>();
            SearchText = string.Empty;
            Quantity = 0;

            OnPropertyChanged(nameof(CurrentOrder));
            OnPropertyChanged(nameof(OrderDetailsList));
            OnPropertyChanged(nameof(SearchText));
            OnPropertyChanged(nameof(Quantity));
            OnPropertyChanged(nameof(OrderTotal));
        }

        // recherche commande
        void SearchOrders()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                // Remettre toute la liste
                var all = db.Orders
                            .Include("Order_Details")
                            .Include("Order_Details.Products")
                            .ToList();
                OrdersList = new ObservableCollection<Orders>(all);
            }
            else
            {
                string term = SearchText.Trim().ToLower();
                var results = db.Orders
                                .Include("Order_Details")
                                .Include("Order_Details.Products")
                                .Where(o =>
                                    o.CustomerID.ToLower().Contains(term) ||
                                    o.ShipCity.ToLower().Contains(term) ||
                                    o.OrderID.ToString().Contains(term))
                                .ToList();

                OrdersList = new ObservableCollection<Orders>(results);
            }

            OnPropertyChanged(nameof(OrdersList));
        }

        // ADD PRODUCT
        void AddProduct()
        {
            if (SelectedProduct == null || Quantity <= 0) return;

            var detail = new Order_Details
            {
                ProductID = SelectedProduct.ProductID,
                Products = SelectedProduct,
                Quantity = (short)Quantity,
                UnitPrice = SelectedProduct.UnitPrice ?? 0,
                Discount = 0
            };

            OrderDetailsList.Add(detail);

            // Recalculer le total
            OnPropertyChanged(nameof(OrderTotal));
            CommandManager.InvalidateRequerySuggested();
        }

        // SAVE ORDER 
        void SaveOrder()
        {
            try
            {
                if (CurrentOrder == null || OrderDetailsList.Count == 0) return;

                foreach (var detail in OrderDetailsList)
                    CurrentOrder.Order_Details.Add(detail);

                db.Orders.Add(CurrentOrder);
                db.SaveChanges();

                OrdersList.Add(CurrentOrder);
                NewOrder(); // pour vider 
                ShowToast(true, "Commande enregistrée avec succès.");
            }
            catch (Exception ex)
            {
                ShowToast(false, $"Échec de l'enregistrement : {ex.Message}");
            }
        }

        // mis ajour de order
        void UpdateOrder()
        {
            try
            {
                if (SelectedOrder == null) return;

            var order = db.Orders
                          .Include("Order_Details")
                          .FirstOrDefault(o => o.OrderID == SelectedOrder.OrderID);

            if (order == null) return;

            order.CustomerID = CurrentOrder.CustomerID;
            order.EmployeeID = CurrentOrder.EmployeeID;
            order.OrderDate = CurrentOrder.OrderDate;
            order.RequiredDate = CurrentOrder.RequiredDate;
            order.ShippedDate = CurrentOrder.ShippedDate;
            order.ShipVia = CurrentOrder.ShipVia;
            order.Freight = CurrentOrder.Freight;
            order.ShipName = CurrentOrder.ShipName;
            order.ShipAddress = CurrentOrder.ShipAddress;
            order.ShipCity = CurrentOrder.ShipCity;
            order.ShipRegion = CurrentOrder.ShipRegion;
            order.ShipPostalCode = CurrentOrder.ShipPostalCode;
            order.ShipCountry = CurrentOrder.ShipCountry;



            db.Order_Details.RemoveRange(order.Order_Details);

            foreach (var detail in OrderDetailsList)
            {
                order.Order_Details.Add(new Order_Details
                {
                    ProductID = detail.ProductID,
                    Quantity = detail.Quantity,
                    UnitPrice = detail.UnitPrice,
                    Discount = detail.Discount
                });
            }

            db.SaveChanges();
            LoadData();
            NewOrder();
                ShowToast(true, "Commande modifier avec succès.");
            }
            catch (Exception ex)
            {
                ShowToast(false, $"Échec de l'enregistrement : {ex.Message}");
            }
        }

        // DELETE 
        void DeleteOrder()
        {
            try { 
            if (SelectedOrder == null) return;

            // Dialogue de confirmation
            var result = MessageBox.Show(
                $"Supprimer la commande #{SelectedOrder.OrderID} du client \"{SelectedOrder.CustomerID}\" ?\n\nCette action est irréversible.",
                "Confirmer la suppression",
                MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            // Recharger l'entite DEPUIS le contexte EF
            var order = db.Orders
                          .Include("Order_Details")
                          .FirstOrDefault(o => o.OrderID == SelectedOrder.OrderID);

            if (order == null) return;

            // Supprimer d'abord les details 
            db.Order_Details.RemoveRange(order.Order_Details);

            // Puis supprimer la commande
            db.Orders.Remove(order);
            db.SaveChanges();

            LoadData();
            NewOrder();
            ShowToast(true, "Commande supprimer avec succès.");
        }
            catch (Exception ex)
            {
                ShowToast(false, $"Échec de l'enregistrement : {ex.Message}");
    }
}

        // ORDER TOTAL 
        public decimal OrderTotal
        {
            get
            {
                if (OrderDetailsList == null || OrderDetailsList.Count == 0)
                    return 0;

                return OrderDetailsList.Sum(d =>
                    d.UnitPrice * d.Quantity * (decimal)(1 - d.Discount));
            }
        }
    }
}