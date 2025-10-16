using System;
using Xunit;
using MakeItOffline.Avalonia.Models.Data;

namespace MakeItOffline.Tests.Models.Data;

/// <summary>
/// Unit tests for Folder entity model
/// </summary>
public class FolderTests
{
    [Fact]
    public void Constructor_ShouldInitializeDefaultValues()
    {
        // Arrange & Act
        var folder = new Folder
        {
            Name = "Test Folder"
        };

        // Assert
        Assert.NotNull(folder.ChildFolders);
        Assert.NotNull(folder.Videos);
        Assert.Empty(folder.ChildFolders);
        Assert.Empty(folder.Videos);
        Assert.False(folder.IsExpanded);
        Assert.Equal(0, folder.SortOrder);
    }

    [Fact]
    public void GetFullPath_RootFolder_ShouldReturnFolderName()
    {
        // Arrange
        var rootFolder = new Folder
        {
            Id = 1,
            Name = "Root",
            ParentFolderId = null
        };

        // Act
        var fullPath = rootFolder.GetFullPath();

        // Assert
        Assert.Equal("Root", fullPath);
    }

    [Fact]
    public void GetFullPath_NestedFolder_ShouldReturnFullPath()
    {
        // Arrange
        var rootFolder = new Folder
        {
            Id = 1,
            Name = "Root",
            ParentFolderId = null
        };

        var childFolder = new Folder
        {
            Id = 2,
            Name = "Child",
            ParentFolderId = 1,
            ParentFolder = rootFolder
        };

        var grandchildFolder = new Folder
        {
            Id = 3,
            Name = "Grandchild",
            ParentFolderId = 2,
            ParentFolder = childFolder
        };

        // Act
        var fullPath = grandchildFolder.GetFullPath();

        // Assert
        Assert.Equal("Root/Child/Grandchild", fullPath);
    }

    [Fact]
    public void GetDepth_RootFolder_ShouldReturnZero()
    {
        // Arrange
        var rootFolder = new Folder
        {
            Id = 1,
            Name = "Root",
            ParentFolderId = null
        };

        // Act
        var depth = rootFolder.GetDepth();

        // Assert
        Assert.Equal(0, depth);
    }

    [Fact]
    public void GetDepth_NestedFolders_ShouldReturnCorrectDepth()
    {
        // Arrange
        var rootFolder = new Folder
        {
            Id = 1,
            Name = "Root",
            ParentFolderId = null
        };

        var childFolder = new Folder
        {
            Id = 2,
            Name = "Child",
            ParentFolderId = 1,
            ParentFolder = rootFolder
        };

        var grandchildFolder = new Folder
        {
            Id = 3,
            Name = "Grandchild",
            ParentFolderId = 2,
            ParentFolder = childFolder
        };

        // Act
        var rootDepth = rootFolder.GetDepth();
        var childDepth = childFolder.GetDepth();
        var grandchildDepth = grandchildFolder.GetDepth();

        // Assert
        Assert.Equal(0, rootDepth);
        Assert.Equal(1, childDepth);
        Assert.Equal(2, grandchildDepth);
    }

    [Fact]
    public void IsDescendantOf_DirectChild_ShouldReturnTrue()
    {
        // Arrange
        var parentFolder = new Folder
        {
            Id = 1,
            Name = "Parent",
            ParentFolderId = null
        };

        var childFolder = new Folder
        {
            Id = 2,
            Name = "Child",
            ParentFolderId = 1,
            ParentFolder = parentFolder
        };

        // Act
        var isDescendant = childFolder.IsDescendantOf(parentFolder);

        // Assert
        Assert.True(isDescendant);
    }

    [Fact]
    public void IsDescendantOf_Grandchild_ShouldReturnTrue()
    {
        // Arrange
        var grandparentFolder = new Folder
        {
            Id = 1,
            Name = "Grandparent",
            ParentFolderId = null
        };

        var parentFolder = new Folder
        {
            Id = 2,
            Name = "Parent",
            ParentFolderId = 1,
            ParentFolder = grandparentFolder
        };

        var childFolder = new Folder
        {
            Id = 3,
            Name = "Child",
            ParentFolderId = 2,
            ParentFolder = parentFolder
        };

        // Act
        var isDescendant = childFolder.IsDescendantOf(grandparentFolder);

        // Assert
        Assert.True(isDescendant);
    }

    [Fact]
    public void IsDescendantOf_NotDescendant_ShouldReturnFalse()
    {
        // Arrange
        var folder1 = new Folder
        {
            Id = 1,
            Name = "Folder 1",
            ParentFolderId = null
        };

        var folder2 = new Folder
        {
            Id = 2,
            Name = "Folder 2",
            ParentFolderId = null
        };

        // Act
        var isDescendant = folder1.IsDescendantOf(folder2);

        // Assert
        Assert.False(isDescendant);
    }

    [Fact]
    public void IsDescendantOf_RootFolder_ShouldReturnFalse()
    {
        // Arrange
        var rootFolder = new Folder
        {
            Id = 1,
            Name = "Root",
            ParentFolderId = null
        };

        var anotherFolder = new Folder
        {
            Id = 2,
            Name = "Another",
            ParentFolderId = null
        };

        // Act
        var isDescendant = rootFolder.IsDescendantOf(anotherFolder);

        // Assert
        Assert.False(isDescendant);
    }

    [Fact]
    public void CreatedAt_ShouldBeSetAutomatically()
    {
        // Arrange
        var beforeCreation = DateTime.UtcNow.AddSeconds(-1);

        // Act
        var folder = new Folder
        {
            Name = "Test"
        };

        var afterCreation = DateTime.UtcNow.AddSeconds(1);

        // Assert
        Assert.True(folder.CreatedAt >= beforeCreation);
        Assert.True(folder.CreatedAt <= afterCreation);
    }

    [Fact]
    public void Properties_ShouldBeSettable()
    {
        // Arrange & Act
        var folder = new Folder
        {
            Name = "My Folder",
            Description = "A test folder",
            Color = "#FF5733",
            Icon = "FolderOpen",
            IsExpanded = true,
            SortOrder = 5
        };

        // Assert
        Assert.Equal("My Folder", folder.Name);
        Assert.Equal("A test folder", folder.Description);
        Assert.Equal("#FF5733", folder.Color);
        Assert.Equal("FolderOpen", folder.Icon);
        Assert.True(folder.IsExpanded);
        Assert.Equal(5, folder.SortOrder);
    }
}
