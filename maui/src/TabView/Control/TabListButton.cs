﻿// <copyright file="TabListButton.cs" company="PlaceholderCompany">
// Copyright (c) PlaceholderCompany. All rights reserved.
// </copyright>

namespace Syncfusion.Maui.Toolkit.TabView
{
    using Microsoft.Maui;
    using Microsoft.Maui.Accessibility;
    using Microsoft.Maui.Controls;
    using Microsoft.Maui.Controls.Shapes;
    using Microsoft.Maui.Graphics;
    using Syncfusion.Maui.Toolkit.EffectsView;
    using Syncfusion.Maui.Toolkit.Helper;
    using Syncfusion.Maui.Toolkit.Internals;
    using Syncfusion.Maui.Toolkit.Popup;
    using System.Linq;
    using SfGrid = Helper.SfGrid;
    using TouchEventArgs = Syncfusion.Maui.Toolkit.Internals.PointerEventArgs;

    /// <summary>
    /// Manages the tab list (hamburger) button and its popup for <see cref="SfTabBar"/>.
    /// </summary>
    internal class TabListButton : ITouchListener
    {
        bool isPressed;
        internal const double ListButtonWidth = 40d;
        const double TabListPopupMinimumWidth = 180d;
        const double TabListPopupMaximumWidth = 280d;
        const double TabListPopupMaximumHeight = 360d;
        const double TabListPopupItemHeight = 48d;
        const double TabListPopupHorizontalOffset = 8d;
        const double TabListPopupVerticalOffset = 4d;
        const double TabListPopupHorizontalPadding = 32d;
        const double TabListPopupImageWidth = 24d;
        const double TabListPopupImageSpacing = 8d;
        const double TabListPopupMeasurementTolerance = 8d;

        readonly SfTabBar owner;
        SfEffectsView? listButtonEffectsView;
        SfGrid? listButtonContainer;
        Label? listButtonIcon;
        Image? listButtonImage;
        TapGestureRecognizer? listButtonTapGestureRecognizer;
        SfPopup? tabListPopup;
        CollectionView? tabListCollectionView;
        bool isUpdatingTabListSelection;

        internal TabListButton(SfTabBar owner)
        {
            this.owner = owner;
        }

        internal SfGrid? Container => this.listButtonContainer;

        internal bool IsPopupOpen => this.tabListPopup?.IsOpen == true;

        internal void ConnectHandler()
        {
            if (this.listButtonTapGestureRecognizer != null)
            {
                this.listButtonTapGestureRecognizer.Tapped -=
                    this.OnListButtonTapped;

                this.listButtonTapGestureRecognizer.Tapped +=
                    this.OnListButtonTapped;
            }
        }

        internal void DisconnectHandler()
        {
            if (this.listButtonTapGestureRecognizer != null)
            {
                this.listButtonTapGestureRecognizer.Tapped -=
                    this.OnListButtonTapped;
            }

            this.CloseTabListPopup();

            if (this.tabListCollectionView != null)
            {
                this.tabListCollectionView.SelectionChanged -=
                    this.OnTabListSelectionChanged;

                this.tabListCollectionView.ItemsSource =
                    null;

                this.tabListCollectionView.SelectedItem =
                    null;
            }

            this.tabListPopup = null;
            this.tabListCollectionView = null;
        }

        internal void InitializeListButton()
        {
            this.listButtonIcon = new Label
            {
                Text = "\u2630",
                FontSize = 21d,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                InputTransparent = true,
                IsVisible = true,
            };
            
            this.listButtonEffectsView = new SfEffectsView();
            this.listButtonEffectsView.ClipToBounds = true;
            this.listButtonEffectsView.ShouldIgnoreTouches = true;

            this.listButtonImage = new Image
            {
                Aspect = Aspect.AspectFit,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                MaximumWidthRequest = ListButtonWidth - 8d,
                MaximumHeightRequest = ListButtonWidth - 8d,
                IsVisible = false,
                InputTransparent = true,
            };

            this.listButtonContainer = new SfGrid
            {
                WidthRequest = ListButtonWidth,
                HeightRequest = ListButtonWidth,
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Start,
                IsVisible = false,
                AutomationId = "SfTabViewListButton",
            };

            this.listButtonContainer.Style = new Style(typeof(SfGrid));
            this.listButtonContainer.Children.Add(this.listButtonEffectsView);
            this.listButtonEffectsView.Children.Add(this.listButtonIcon);
            this.listButtonEffectsView.Children.Add(this.listButtonImage);

            SemanticProperties.SetDescription(
                this.listButtonContainer,
                "Show all tabs");

            this.listButtonTapGestureRecognizer = new TapGestureRecognizer();
            this.listButtonTapGestureRecognizer.Tapped += this.OnListButtonTapped;
            this.listButtonContainer.GestureRecognizers.Add(
                this.listButtonTapGestureRecognizer);

            this.listButtonContainer.AddTouchListener(this);

            // Re-apply the current TabListButtonImageSource so that a value set
            // before the list button was constructed (e.g. via
            // SfTabView.InitializeHeaderContainer routing the property into the
            // tab bar prior to InitializeListButton) is honored.
            this.UpdateListButtonImageSource();
        }

        internal void UpdateListButtonImageSource()
        {
            if (this.listButtonIcon == null || this.listButtonImage == null)
            {
                return;
            }

            ImageSource? source = this.owner.TabListButtonImageSource;
            if (source == null)
            {
                this.listButtonImage.Source = null;
                this.listButtonImage.IsVisible = false;
                this.listButtonIcon.IsVisible = true;
                return;
            }

            this.listButtonImage.Source = source;
            this.listButtonImage.IsVisible = true;
            this.listButtonIcon.IsVisible = false;
        }

        void EnsureTabListPopup()
        {
            if (this.tabListPopup != null &&
                this.tabListCollectionView != null)
            {
                return;
            }

            this.tabListCollectionView = new CollectionView
            {
                SelectionMode = SelectionMode.Single,
                ItemSizingStrategy = ItemSizingStrategy.MeasureFirstItem,
                ItemsLayout = new LinearItemsLayout(ItemsLayoutOrientation.Vertical)
                {
                    ItemSpacing = 0d,
                },
                ItemTemplate = this.CreateTabListItemTemplate(),
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Never,
                VerticalScrollBarVisibility = ScrollBarVisibility.Default,
                EmptyView = new Label
                {
                    Text = "No tabs available",
                    Padding = new Thickness(16d),
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                },
            };

            this.tabListCollectionView.SelectionChanged += this.OnTabListSelectionChanged;

            this.tabListPopup = new SfPopup
            {
                ShowHeader = false,
                ShowFooter = false,
                ShowCloseButton = false,
                AutoSizeMode = PopupAutoSizeMode.None,
                PopupStyle = new PopupStyle
                {
                    CornerRadius = 4d,
                },
                ContentTemplate = new DataTemplate(() =>
                {
                    return this.tabListCollectionView;
                }),
            };

            this.tabListPopup.Closed += this.OnTabListPopupClosed;
        }

        void OnTabListPopupClosed(object? sender, EventArgs e)
        {
            if (this.listButtonEffectsView != null)
            {
                this.listButtonEffectsView.Reset();
            }
        }

        double CalculateTabListPopupHeight(int visibleItemCount)
        {
            if (visibleItemCount <= 0)
            {
                return TabListPopupItemHeight;
            }

            double desiredHeight = visibleItemCount * TabListPopupItemHeight;
            return Math.Min(desiredHeight, TabListPopupMaximumHeight);
        }

        double CalculateTabListPopupWidth(IReadOnlyList<SfTabItem> visibleItems)
        {
            if (visibleItems == null ||
                visibleItems.Count == 0)
            {
                return TabListPopupMinimumWidth;
            }

            double maximumItemWidth = 0d;
            foreach (SfTabItem item in visibleItems)
            {
                if (item == null || !item.IsVisible)
                {
                    continue;
                }

                var measurementLabel = new Label
                {
                    Text = item.Header ?? string.Empty,
                    FontFamily = item.FontFamily,
                    FontSize = item.FontSize,
                    FontAttributes = item.FontAttributes,
                    LineBreakMode = LineBreakMode.NoWrap,
                    MaxLines = 1,
                };

                Size measuredSize = measurementLabel.Measure(double.PositiveInfinity, TabListPopupItemHeight);
                double currentItemWidth = measuredSize.Width + TabListPopupHorizontalPadding + TabListPopupMeasurementTolerance;
                if (item.ImageSource != null)
                {
                    currentItemWidth += TabListPopupImageWidth + TabListPopupImageSpacing;
                }

                maximumItemWidth = Math.Max(maximumItemWidth, currentItemWidth);
            }

            return Math.Clamp(maximumItemWidth, TabListPopupMinimumWidth, TabListPopupMaximumWidth);
        }

        List<SfTabItem> GetVisibleTabItems()
        {
            if (this.owner.Items == null || this.owner.Items.Count == 0)
            {
                return new List<SfTabItem>();
            }

            return this.owner.Items.Where(item => item != null && item.IsVisible).ToList();
        }

        DataTemplate CreateTabListItemTemplate()
        {
            return new DataTemplate(() =>
            {
                var itemImage = new Image
                {
                    MaximumWidthRequest = 24d,
                    MaximumHeightRequest = 24d,
                    Aspect = Aspect.AspectFit,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                };

                itemImage.SetBinding(Image.SourceProperty, BindingHelper.CreateBinding(nameof(SfTabItem.ImageSource), getter: static (SfTabItem item) => item.ImageSource));

                var headerLabel = new Label
                {
                    FontSize = 14d,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    MaxLines = 1,
                    HorizontalOptions = LayoutOptions.Fill,
                    VerticalOptions = LayoutOptions.Center,
                    VerticalTextAlignment = TextAlignment.Center,
                };

                headerLabel.SetBinding(Label.TextProperty, BindingHelper.CreateBinding(nameof(SfTabItem.Header), getter: static (SfTabItem item) => item.Header));
                headerLabel.SetBinding(Label.TextColorProperty, BindingHelper.CreateBinding(nameof(SfTabBar.TabListItemTextColor), getter: static (SfTabBar bar) => bar.TabListItemTextColor, source: owner));
                headerLabel.SetBinding(Label.FontFamilyProperty, BindingHelper.CreateBinding(nameof(SfTabItem.FontFamily), getter: static (SfTabItem item) => item.FontFamily));
                headerLabel.SetBinding(Label.FontSizeProperty, BindingHelper.CreateBinding(nameof(SfTabItem.FontSize), getter: static (SfTabItem item) => item.FontSize));
                headerLabel.SetBinding(Label.FontAttributesProperty, BindingHelper.CreateBinding(nameof(SfTabItem.FontAttributes), getter: static (SfTabItem item) => item.FontAttributes));

                var itemGrid = new Grid
                {
                    HeightRequest = TabListPopupItemHeight,
                    Padding = new Thickness(16d, 0d),
                    ColumnSpacing = 8d,
                    RowSpacing = 0d,
                    ColumnDefinitions =
                    {
                        new ColumnDefinition
                        {
                            Width = GridLength.Auto,
                        },
                        new ColumnDefinition
                        {
                            Width = GridLength.Star,
                        },
                    },
                };

                Grid.SetRow(itemImage, 0);
                Grid.SetColumn(itemImage, 0);
                Grid.SetRow(headerLabel, 0);
                Grid.SetColumn(headerLabel, 1);
                itemGrid.Children.Add(itemImage);
                itemGrid.Children.Add(headerLabel);
                var normalState = new VisualState
                {
                    Name = VisualStateManager.CommonStates.Normal,
                };

                normalState.Setters.Add(new Setter
                {
                    Property = VisualElement.BackgroundColorProperty,
                    Value = Colors.Transparent,
                });

                var pointerOverState = new VisualState
                {
                    Name = "PointerOver",
                };

                pointerOverState.Setters.Add(new Setter
                {
                    Property = VisualElement.BackgroundColorProperty,
                    Value = this.owner.TabListItemHoverBackground,
                });

                var selectedState = new VisualState
                {
                    Name = VisualStateManager.CommonStates.Selected,
                };

                selectedState.Setters.Add(new Setter
                {
                    Property = VisualElement.BackgroundColorProperty,
                    Value = this.owner.TabListItemSelectedBackground,
                });

                VisualStateManager.SetVisualStateGroups(
                    itemGrid,
                    new VisualStateGroupList
                    {
                        new VisualStateGroup
                        {
                            Name = "CommonStates",
                            States =
                            {
                                normalState,
                                pointerOverState,
                                selectedState
                            },
                        },
                    });

                SemanticProperties.SetDescription(itemGrid, "Tab list item");
                return itemGrid;
            });
        }

        void OnListButtonTapped(object? sender, TappedEventArgs e)
        {
            if (this.owner.EnableRippleAnimation)
            {
                listButtonEffectsView?.ApplyEffects();
            }

            this.ShowTabListPopup();
        }

        /// <summary>
        /// Handles pointer actions to apply the same hover and pressed visual
        /// states as the scroll (arrow) buttons.
        /// </summary>
        public void OnTouch(TouchEventArgs e)
        {
            switch (e.Action)
            {
                case PointerActions.Pressed:
                    this.isPressed = true;
                    if (this.listButtonEffectsView != null &&
                        this.owner.EnableRippleAnimation)
                    {
                        this.listButtonEffectsView.ApplyEffects(
                            SfEffects.Ripple,
                            RippleStartPosition.Default,
                            new System.Drawing.Point(
                                (int)e.TouchPoint.X,
                                (int)e.TouchPoint.Y),
                            false);
                    }

                    break;

                case PointerActions.Released:
                    if (this.isPressed && this.listButtonEffectsView != null)
                    {
                        this.isPressed = false;
                        this.listButtonEffectsView.Reset();
                    }

                    break;

                case PointerActions.Entered:
                    if (this.listButtonEffectsView != null)
                    {
                        this.listButtonEffectsView.HighlightBackground =
                            this.owner.HoverBackground;
                        this.listButtonEffectsView.ApplyEffects(
                            SfEffects.Highlight);
                    }

                    break;

                case PointerActions.Exited:
                case PointerActions.Cancelled:
                    this.isPressed = false;
                    if (this.listButtonEffectsView != null)
                    {
                        this.listButtonEffectsView.Reset();
                    }

                    break;
            }
        }

        void ShowTabListPopup()
        {
            if (this.listButtonContainer == null || !this.listButtonContainer.IsVisible)
            {
                return;
            }

            List<SfTabItem> visibleItems = this.GetVisibleTabItems();
            if (visibleItems.Count == 0)
            {
                return;
            }

            this.EnsureTabListPopup();
            if (this.tabListPopup == null || this.tabListCollectionView == null)
            {
                return;
            }

            int selectedIndex = (int)this.owner.SelectedIndex;
            SfTabItem? selectedItem = null;
            if (selectedIndex >= 0 && selectedIndex < this.owner.Items.Count)
            {
                SfTabItem candidate = this.owner.Items[selectedIndex];

                if (candidate.IsVisible)
                {
                    selectedItem = candidate;
                }
            }

            double popupHeight = this.CalculateTabListPopupHeight(visibleItems.Count);
            double popupWidth = this.CalculateTabListPopupWidth(visibleItems);
            this.isUpdatingTabListSelection = true;
            try
            {
                this.tabListCollectionView.ItemsSource = visibleItems;
                this.tabListCollectionView.WidthRequest = popupWidth;
                this.tabListCollectionView.HeightRequest = popupHeight;
                this.tabListCollectionView.SelectedItem = selectedItem;
                this.tabListPopup.WidthRequest = popupWidth;
                this.tabListPopup.HeightRequest = popupHeight;
                this.tabListPopup.RelativeView = this.listButtonContainer;
                this.tabListPopup.RelativePosition = this.GetListPopupRelativePosition();
                this.tabListPopup.AbsoluteX = (int)this.GetListPopupAbsoluteX();
                this.tabListPopup.AbsoluteY = (int)this.GetListPopupAbsoluteY();
                this.tabListPopup.IsOpen = true;
                if (selectedItem != null)
                {
                    this.tabListCollectionView.ScrollTo( selectedItem, position: ScrollToPosition.MakeVisible, animate: false);
                }
            }
            finally
            {
                this.isUpdatingTabListSelection = false;
            }
        }

        PopupRelativePosition GetListPopupRelativePosition()
        {
            switch (this.owner.Placement)
            {
                case TabBarPlacement.Bottom:
                    return PopupRelativePosition.AlignTop;
                case TabBarPlacement.Top:
                    return PopupRelativePosition.AlignBottom;
                case TabBarPlacement.Left:
                    return PopupRelativePosition.AlignToRightOf;
                case TabBarPlacement.Right:
                    return PopupRelativePosition.AlignToLeftOf;
                default:
                    return PopupRelativePosition.AlignBottom;
            }
        }

        double GetListPopupAbsoluteX()
        {
            switch (this.owner.Placement)
            {
                case TabBarPlacement.Left:
                    return TabListPopupHorizontalOffset;
                case TabBarPlacement.Right:
                    return -TabListPopupHorizontalOffset;
                default:
                    return TabListPopupHorizontalOffset;
            }
        }

        double GetListPopupAbsoluteY()
        {
            switch (this.owner.Placement)
            {
                case TabBarPlacement.Bottom:
                    return -TabListPopupVerticalOffset;
                case TabBarPlacement.Top:
                    return TabListPopupVerticalOffset;
                default:
                    return 0d;
            }
        }

        void OnTabListSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (this.isUpdatingTabListSelection)
            {
                return;
            }

            if (e.CurrentSelection.Count == 0 || e.CurrentSelection[0] is not SfTabItem selectedItem)
            {
                return;
            }

            int targetIndex = this.owner.Items.IndexOf(selectedItem);

            if (targetIndex < 0)
            {
                this.CloseTabListPopup();
                return;
            }

            if (targetIndex == (int)this.owner.SelectedIndex)
            {
                this.CloseTabListPopup();
                return;
            }

            var tappedEventArgs = new TabItemTappedEventArgs
            {
                TabItem = selectedItem,
            };

            this.owner.RaiseTabItemTappedEvent(tappedEventArgs);
            if (tappedEventArgs.Cancel)
            {
                this.RestoreTabListPopupSelection();
                return;
            }

            var changingEventArgs = new SelectionChangingEventArgs
            {
                Index = targetIndex,
            };

            this.owner.RaiseSelectionChangingEvent(changingEventArgs);
            if (changingEventArgs.Cancel)
            {
                this.RestoreTabListPopupSelection();
                return;
            }

            this.owner.SelectedIndex = targetIndex;
            this.owner.UpdateScrollViewPosition(targetIndex);
            this.CloseTabListPopup();
        }

        internal void RestoreTabListPopupSelection()
        {
            if (this.tabListCollectionView == null)
            {
                return;
            }

            this.isUpdatingTabListSelection = true;
            try
            {
                int selectedIndex = (int)this.owner.SelectedIndex;
                SfTabItem? selectedItem = selectedIndex >= 0 && selectedIndex < this.owner.Items.Count ? this.owner.Items[selectedIndex] : null;
                this.tabListCollectionView.SelectedItem = selectedItem;
            }
            finally
            {
                this.isUpdatingTabListSelection = false;
            }
        }

        internal void CloseTabListPopup()
        {
            if (this.tabListPopup != null)
            {
                this.tabListPopup.IsOpen = false;
            }
        }
    }
}
