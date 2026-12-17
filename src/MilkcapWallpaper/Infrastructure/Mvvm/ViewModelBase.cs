using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace MilkcapWallpaper.Infrastructure.Mvvm;

public class ViewModelBase : INotifyPropertyChanged
{
	public static bool IsDesignMode { get; }

	public event PropertyChangedEventHandler PropertyChanged;

	static ViewModelBase()
	{
		IsDesignMode = DesignerProperties.GetIsInDesignMode(new DependencyObject());
	}

	public virtual void RaisePropertyChanged([CallerMemberName] string propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	protected void Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
	{
		if (!Equals(field, value))
		{
			field = value;
			RaisePropertyChanged(propertyName);
		}
	}
}
