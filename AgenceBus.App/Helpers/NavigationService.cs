using System;

namespace AgenceBus.App.Helpers
{
    public class NavigationService
    {
        private readonly Action<ViewModelBase?> _setCurrentViewModel;

        public NavigationService(Action<ViewModelBase?> setCurrentViewModel)
        {
            _setCurrentViewModel = setCurrentViewModel ?? throw new ArgumentNullException(nameof(setCurrentViewModel));
        }

        public void NavigateTo(ViewModelBase? viewModel)
        {
            _setCurrentViewModel(viewModel);
        }
    }
}