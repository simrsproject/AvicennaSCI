/*
===============================================================================
                       Persistence Layer and Business Objects
===============================================================================
                    Date Generated       : 2026-12-29 02:56:48 PM
===============================================================================
				Author: Wiliam Decosta (wiliamdecosta@gmail.com) - YBRS
===============================================================================
*/

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.ComponentModel;
using System.Xml.Serialization;
using Temiang.Dal.Core;
using Temiang.Dal.Interfaces;
using Temiang.Dal.DynamicQuery;

namespace Temiang.Avicenna.BusinessObject
{
    [Serializable]
    abstract public class esVwEmployeeLookupCollection : esEntityCollectionWAuditLog
    {
        public esVwEmployeeLookupCollection()
        {

        }


        protected override string GetCollectionName()
        {
            return "VwEmployeeLookupCollection";
        }

        #region Query Logic
        protected void InitQuery(esVwEmployeeLookupQuery query)
        {
            query.OnLoadDelegate = this.OnQueryLoaded;
            query.es2.Connection = ((IEntityCollection)this).Connection;
        }

        protected bool OnQueryLoaded(DataTable table)
        {
            this.PopulateCollection(table);
            return (this.RowCount > 0) ? true : false;
        }

        protected override void HookupQuery(esDynamicQuery query)
        {
            this.InitQuery(query as esVwEmployeeLookupQuery);
        }
        #endregion

        virtual public VwEmployeeLookup DetachEntity(VwEmployeeLookup entity)
        {
            return base.DetachEntity(entity) as VwEmployeeLookup;
        }

        virtual public VwEmployeeLookup AttachEntity(VwEmployeeLookup entity)
        {
            return base.AttachEntity(entity) as VwEmployeeLookup;
        }

        virtual public void Combine(VwEmployeeLookupCollection collection)
        {
            base.Combine(collection);
        }

        new public VwEmployeeLookup this[int index]
        {
            get
            {
                return base[index] as VwEmployeeLookup;
            }
        }

        public override Type GetEntityType()
        {
            return typeof(VwEmployeeLookup);
        }
    }

    [Serializable]
    abstract public class esVwEmployeeLookup : esEntityWAuditLog
    {
        /// <summary>
        /// Used internally by the entity's DynamicQuery mechanism.
        /// </summary>
        virtual protected esVwEmployeeLookupQuery GetDynamicQuery()
        {
            return null;
        }

        public esVwEmployeeLookup()
        {
        }

        public esVwEmployeeLookup(DataRow row)
            : base(row)
        {
        }


        #region LoadByPrimaryKey
        #endregion

        #region Properties

        public override void SetProperties(IDictionary values)
        {
            foreach (string propertyName in values.Keys)
            {
                this.SetProperty(propertyName, values[propertyName]);
            }
        }

        public override void SetProperty(string name, object value)
        {
            if (this.Row == null) this.AddNew();

            esColumnMetadata col = this.Meta.Columns.FindByPropertyName(name);
            if (col != null)
            {
                if (value == null || value is System.String)
                {
                    // Use the strongly typed property
                    switch (name)
                    {
                        case "PersonID": this.str.PersonID = (string)value; break;
                        case "EmployeeNumber": this.str.EmployeeNumber = (string)value; break;
                        case "EmployeeName": this.str.EmployeeName = (string)value; break;
                        case "SupervisorId": this.str.SupervisorId = (string)value; break;
                    }
                }
                else
                {
                    switch (name)
                    {
                        case "PersonID":

                            if (value == null || value is System.Int32)
                                this.PersonID = (System.Int32?)value;
                            break;
                        case "SupervisorId":

                            if (value == null || value is System.Int32)
                                this.SupervisorId = (System.Int32?)value;
                            break;

                        default:
                            break;
                    }
                }
            }
            else if (this.Row.Table.Columns.Contains(name))
            {
                this.Row[name] = value;
            }
            else
            {
                throw new Exception("SetProperty Error: '" + name + "' not found");
            }
        }

        /// <summary>
        /// Maps to VwEmployeeLookup.PersonID
        /// </summary>
        virtual public System.Int32? PersonID
        {
            get
            {
                return base.GetSystemInt32(VwEmployeeLookupMetadata.ColumnNames.PersonID);
            }

            set
            {
                base.SetSystemInt32(VwEmployeeLookupMetadata.ColumnNames.PersonID, value);
            }
        }
        /// <summary>
        /// Maps to VwEmployeeLookup.EmployeeNumber
        /// </summary>
        virtual public System.String EmployeeNumber
        {
            get
            {
                return base.GetSystemString(VwEmployeeLookupMetadata.ColumnNames.EmployeeNumber);
            }

            set
            {
                base.SetSystemString(VwEmployeeLookupMetadata.ColumnNames.EmployeeNumber, value);
            }
        }
        /// <summary>
        /// Maps to VwEmployeeLookup.EmployeeName
        /// </summary>
        virtual public System.String EmployeeName
        {
            get
            {
                return base.GetSystemString(VwEmployeeLookupMetadata.ColumnNames.EmployeeName);
            }

            set
            {
                base.SetSystemString(VwEmployeeLookupMetadata.ColumnNames.EmployeeName, value);
            }
        }
        /// <summary>
        /// Maps to VwEmployeeLookup.SupervisorId
        /// </summary>
        virtual public System.Int32? SupervisorId
        {
            get
            {
                return base.GetSystemInt32(VwEmployeeLookupMetadata.ColumnNames.SupervisorId);
            }

            set
            {
                base.SetSystemInt32(VwEmployeeLookupMetadata.ColumnNames.SupervisorId, value);
            }
        }


        #endregion

        #region String Properties

        /// <summary>
        /// Converts an entity's properties to
        /// and from strings.
        /// </summary>
        /// <remarks>
        /// The str properties Get and Set provide easy conversion
        /// between a string and a property's data type. Not all
        /// data types will get a str property.
        /// </remarks>
        /// <example>
        /// Set a datetime from a string.
        /// <code>
        /// Employees entity = new Employees();
        /// entity.LoadByPrimaryKey(10);
        /// entity.str.HireDate = "2007-01-01 00:00:00";
        /// entity.Save();
        /// </code>
        /// Get a datetime as a string.
        /// <code>
        /// Employees entity = new Employees();
        /// entity.LoadByPrimaryKey(10);
        /// string theDate = entity.str.HireDate;
        /// </code>
        /// </example>
        [BrowsableAttribute(false)]
        public esStrings str
        {
            get
            {
                if (esstrings == null)
                {
                    esstrings = new esStrings(this);
                }
                return esstrings;
            }
        }

        [Serializable]
        sealed public class esStrings
        {
            public esStrings(esVwEmployeeLookup entity)
            {
                this.entity = entity;
            }
            public System.String PersonID
            {
                get
                {
                    System.Int32? data = entity.PersonID;
                    return (data == null) ? String.Empty : Convert.ToString(data);
                }

                set
                {
                    if (value == null || value.Length == 0) entity.PersonID = null;
                    else entity.PersonID = Convert.ToInt32(value);
                }
            }
            public System.String EmployeeNumber
            {
                get
                {
                    System.String data = entity.EmployeeNumber;
                    return (data == null) ? String.Empty : Convert.ToString(data);
                }

                set
                {
                    if (value == null || value.Length == 0) entity.EmployeeNumber = null;
                    else entity.EmployeeNumber = Convert.ToString(value);
                }
            }
            public System.String EmployeeName
            {
                get
                {
                    System.String data = entity.EmployeeName;
                    return (data == null) ? String.Empty : Convert.ToString(data);
                }

                set
                {
                    if (value == null || value.Length == 0) entity.EmployeeName = null;
                    else entity.EmployeeName = Convert.ToString(value);
                }
            }
            public System.String SupervisorId
            {
                get
                {
                    System.Int32? data = entity.SupervisorId;
                    return (data == null) ? String.Empty : Convert.ToString(data);
                }

                set
                {
                    if (value == null || value.Length == 0) entity.SupervisorId = null;
                    else entity.SupervisorId = Convert.ToInt32(value);
                }
            }

            private esVwEmployeeLookup entity;
        }
        #endregion

        #region Query Logic
        protected void InitQuery(esVwEmployeeLookupQuery query)
        {
            query.OnLoadDelegate = this.OnQueryLoaded;
            query.es2.Connection = ((IEntity)this).Connection;
        }

        [System.Diagnostics.DebuggerNonUserCode]
        protected bool OnQueryLoaded(DataTable table)
        {
            bool dataFound = this.PopulateEntity(table);

            if (this.RowCount > 1)
            {
                throw new Exception("esVwEmployeeLookup can only hold one record of data");
            }

            return dataFound;
        }
        #endregion

        [NonSerialized]
        private esStrings esstrings;
    }


    public partial class VwEmployeeLookup : esVwEmployeeLookup
    {
    }

    [Serializable]
    abstract public class esVwEmployeeLookupQuery : esDynamicQuery
    {

        override protected IMetadata Meta
        {
            get
            {
                return VwEmployeeLookupMetadata.Meta();
            }
        }

        public esQueryItem PersonID
        {
            get
            {
                return new esQueryItem(this, VwEmployeeLookupMetadata.ColumnNames.PersonID, esSystemType.Int32);
            }
        }
        public esQueryItem EmployeeNumber
        {
            get
            {
                return new esQueryItem(this, VwEmployeeLookupMetadata.ColumnNames.EmployeeNumber, esSystemType.String);
            }
        }
        public esQueryItem EmployeeName
        {
            get
            {
                return new esQueryItem(this, VwEmployeeLookupMetadata.ColumnNames.EmployeeName, esSystemType.String);
            }
        }
        public esQueryItem SupervisorId
        {
            get
            {
                return new esQueryItem(this, VwEmployeeLookupMetadata.ColumnNames.SupervisorId, esSystemType.Int32);
            }
        }
    }

    [System.Diagnostics.DebuggerDisplay("Count = {Count}")]
    [Serializable]
    [XmlType("VwEmployeeLookupCollection")]
    public partial class VwEmployeeLookupCollection : esVwEmployeeLookupCollection, IEnumerable<VwEmployeeLookup>
    {
        public VwEmployeeLookupCollection()
        {

        }

        public static implicit operator List<VwEmployeeLookup>(VwEmployeeLookupCollection coll)
        {
            List<VwEmployeeLookup> list = new List<VwEmployeeLookup>();

            foreach (VwEmployeeLookup emp in coll)
            {
                list.Add(emp);
            }

            return list;
        }

        #region Housekeeping methods
        override protected IMetadata Meta
        {
            get
            {
                return VwEmployeeLookupMetadata.Meta();
            }
        }

        override protected esDynamicQuery GetDynamicQuery()
        {
            if (this.query == null)
            {
                this.query = new VwEmployeeLookupQuery();
                this.InitQuery(query);
            }
            return this.query;
        }

        override protected esEntity CreateEntityForCollection(DataRow row)
        {
            return new VwEmployeeLookup(row);
        }

        override protected esEntity CreateEntity()
        {
            return new VwEmployeeLookup();
        }

        #endregion

        [BrowsableAttribute(false)]
        public VwEmployeeLookupQuery Query
        {
            get
            {
                if (this.query == null)
                {
                    this.query = new VwEmployeeLookupQuery();
                    base.InitQuery(this.query);
                }

                return this.query;
            }
        }

        /// <summary>
        /// Useful for building up conditional queries.
        /// In most cases, before loading an entity or collection,
        /// you should instantiate a new one. This method was added
        /// to handle specialized circumstances, and should not be
        /// used as a substitute for that.
        /// </summary>
        /// <remarks>
        /// This just sets obj.Query to null/Nothing.
        /// In most cases, you will 'new' your object before
        /// loading it, rather than calling this method.
        /// It only affects obj.Query.Load(), so is not useful
        /// when Joins are involved, or for many other situations.
        /// Because it clears out any obj.Query.Where clauses,
        /// it can be useful for building conditional queries on the fly.
        /// <code>
        /// public bool ReQuery(string lastName, string firstName)
        /// {
        ///     this.QueryReset();
        ///     
        ///     if(!String.IsNullOrEmpty(lastName))
        ///     {
        ///         this.Query.Where(
        ///             this.Query.LastName == lastName);
        ///     }
        ///     if(!String.IsNullOrEmpty(firstName))
        ///     {
        ///         this.Query.Where(
        ///             this.Query.FirstName == firstName);
        ///     }
        ///     
        ///     return this.Query.Load();
        /// }
        /// </code>
        /// <code lang="vbnet">
        /// Public Function ReQuery(ByVal lastName As String, _
        ///     ByVal firstName As String) As Boolean
        /// 
        ///     Me.QueryReset()
        /// 
        ///     If Not [String].IsNullOrEmpty(lastName) Then
        ///         Me.Query.Where(Me.Query.LastName = lastName)
        ///     End If
        ///     If Not [String].IsNullOrEmpty(firstName) Then
        ///         Me.Query.Where(Me.Query.FirstName = firstName)
        ///     End If
        /// 
        ///     Return Me.Query.Load()
        /// End Function
        /// </code>
        /// </remarks>
        public void QueryReset()
        {
            this.query = null;
        }

        /// <summary>
        /// Used to custom load a Join query.
        /// Returns true if at least one record was loaded.
        /// </summary>
        /// <remarks>
        /// Provides support for InnerJoin, LeftJoin,
        /// RightJoin, and FullJoin. You must provide an alias
        /// for each query when instantiating them.
        /// <code>
        /// EmployeeCollection collection = new EmployeeCollection();
        /// 
        /// EmployeeQuery emp = new EmployeeQuery("eq");
        /// CustomerQuery cust = new CustomerQuery("cq");
        /// 
        /// emp.Select(emp.EmployeeID, emp.LastName, cust.CustomerName);
        /// emp.LeftJoin(cust).On(emp.EmployeeID == cust.StaffAssigned);
        /// 
        /// collection.Load(emp);
        /// </code>
        /// <code lang="vbnet">
        /// Dim collection As New EmployeeCollection()
        /// 
        /// Dim emp As New EmployeeQuery("eq")
        /// Dim cust As New CustomerQuery("cq")
        /// 
        /// emp.Select(emp.EmployeeID, emp.LastName, cust.CustomerName)
        /// emp.LeftJoin(cust).On(emp.EmployeeID = cust.StaffAssigned)
        /// 
        /// collection.Load(emp)
        /// </code>
        /// </remarks>
        /// <param name="query">The query object instance name.</param>
        /// <returns>True if at least one record was loaded.</returns>
        public bool Load(VwEmployeeLookupQuery query)
        {
            this.query = query;
            base.InitQuery(this.query);
            return this.Query.Load();
        }

        /// <summary>
        /// Adds a new entity to the collection.
        /// Always calls AddNew() on the entity, in case it is overridden.
        /// </summary>
        public VwEmployeeLookup AddNew()
        {
            VwEmployeeLookup entity = base.AddNewEntity() as VwEmployeeLookup;

            return entity;
        }
        public VwEmployeeLookup FindByPrimaryKey(String standardReferenceID)
        {
            return base.FindByPrimaryKey(standardReferenceID) as VwEmployeeLookup;
        }

        #region IEnumerable< VwEmployeeLookup> Members

        IEnumerator<VwEmployeeLookup> IEnumerable<VwEmployeeLookup>.GetEnumerator()
        {
            System.Collections.IEnumerable enumer = this as System.Collections.IEnumerable;
            System.Collections.IEnumerator iterator = enumer.GetEnumerator();

            while (iterator.MoveNext())
            {
                yield return iterator.Current as VwEmployeeLookup;
            }
        }

        #endregion

        private VwEmployeeLookupQuery query;
    }


    /// <summary>
    /// Encapsulates the 'VwEmployeeLookup' table
    /// </summary>
    [System.Diagnostics.DebuggerDisplay("VwEmployeeLookup ({StandardReferenceID})")]
    [Serializable]
    public partial class VwEmployeeLookup : esVwEmployeeLookup
    {
        public VwEmployeeLookup()
        {
        }

        public VwEmployeeLookup(DataRow row)
            : base(row)
        {
        }

        #region Housekeeping methods
        override protected IMetadata Meta
        {
            get
            {
                return VwEmployeeLookupMetadata.Meta();
            }
        }

        override protected esVwEmployeeLookupQuery GetDynamicQuery()
        {
            if (this.query == null)
            {
                this.query = new VwEmployeeLookupQuery();
                this.InitQuery(query);
            }
            return this.query;
        }
        #endregion

        [BrowsableAttribute(false)]
        public VwEmployeeLookupQuery Query
        {
            get
            {
                if (this.query == null)
                {
                    this.query = new VwEmployeeLookupQuery();
                    base.InitQuery(this.query);
                }

                return this.query;
            }
        }

        /// <summary>
        /// Useful for building up conditional queries.
        /// In most cases, before loading an entity or collection,
        /// you should instantiate a new one. This method was added
        /// to handle specialized circumstances, and should not be
        /// used as a substitute for that.
        /// </summary>
        /// <remarks>
        /// This just sets obj.Query to null/Nothing.
        /// In most cases, you will 'new' your object before
        /// loading it, rather than calling this method.
        /// It only affects obj.Query.Load(), so is not useful
        /// when Joins are involved, or for many other situations.
        /// Because it clears out any obj.Query.Where clauses,
        /// it can be useful for building conditional queries on the fly.
        /// <code>
        /// public bool ReQuery(string lastName, string firstName)
        /// {
        ///     this.QueryReset();
        ///     
        ///     if(!String.IsNullOrEmpty(lastName))
        ///     {
        ///         this.Query.Where(
        ///             this.Query.LastName == lastName);
        ///     }
        ///     if(!String.IsNullOrEmpty(firstName))
        ///     {
        ///         this.Query.Where(
        ///             this.Query.FirstName == firstName);
        ///     }
        ///     
        ///     return this.Query.Load();
        /// }
        /// </code>
        /// <code lang="vbnet">
        /// Public Function ReQuery(ByVal lastName As String, _
        ///     ByVal firstName As String) As Boolean
        /// 
        ///     Me.QueryReset()
        /// 
        ///     If Not [String].IsNullOrEmpty(lastName) Then
        ///         Me.Query.Where(Me.Query.LastName = lastName)
        ///     End If
        ///     If Not [String].IsNullOrEmpty(firstName) Then
        ///         Me.Query.Where(Me.Query.FirstName = firstName)
        ///     End If
        /// 
        ///     Return Me.Query.Load()
        /// End Function
        /// </code>
        /// </remarks>
        public void QueryReset()
        {
            this.query = null;
        }

        /// <summary>
        /// Used to custom load a Join query.
        /// Returns true if at least one row is loaded.
        /// For an entity, an exception will be thrown
        /// if more than one row is loaded.
        /// </summary>
        /// <remarks>
        /// Provides support for InnerJoin, LeftJoin,
        /// RightJoin, and FullJoin. You must provide an alias
        /// for each query when instantiating them.
        /// <code>
        /// EmployeeCollection collection = new EmployeeCollection();
        /// 
        /// EmployeeQuery emp = new EmployeeQuery("eq");
        /// CustomerQuery cust = new CustomerQuery("cq");
        /// 
        /// emp.Select(emp.EmployeeID, emp.LastName, cust.CustomerName);
        /// emp.LeftJoin(cust).On(emp.EmployeeID == cust.StaffAssigned);
        /// 
        /// collection.Load(emp);
        /// </code>
        /// <code lang="vbnet">
        /// Dim collection As New EmployeeCollection()
        /// 
        /// Dim emp As New EmployeeQuery("eq")
        /// Dim cust As New CustomerQuery("cq")
        /// 
        /// emp.Select(emp.EmployeeID, emp.LastName, cust.CustomerName)
        /// emp.LeftJoin(cust).On(emp.EmployeeID = cust.StaffAssigned)
        /// 
        /// collection.Load(emp)
        /// </code>
        /// </remarks>
        /// <param name="query">The query object instance name.</param>
        /// <returns>True if at least one record was loaded.</returns>
        public bool Load(VwEmployeeLookupQuery query)
        {
            this.query = query;
            base.InitQuery(this.query);
            return this.Query.Load();
        }

        private VwEmployeeLookupQuery query;
    }

    [System.Diagnostics.DebuggerDisplay("LastQuery = {es.LastQuery}")]
    [Serializable]
    public partial class VwEmployeeLookupQuery : esVwEmployeeLookupQuery
    {
        public VwEmployeeLookupQuery()
        {

        }

        public VwEmployeeLookupQuery(string joinAlias)
        {
            this.es.JoinAlias = joinAlias;
        }

        override protected string GetQueryName()
        {
            return "VwEmployeeLookupQuery";
        }
    }

    [Serializable]
    public partial class VwEmployeeLookupMetadata : esMetadata, IMetadata
    {
        #region Protected Constructor
        protected VwEmployeeLookupMetadata()
        {
            _columns = new esColumnMetadataCollection();
            esColumnMetadata c;

            c = new esColumnMetadata(VwEmployeeLookupMetadata.ColumnNames.PersonID, 0, typeof(System.Int32), esSystemType.Int32);
            c.PropertyName = VwEmployeeLookupMetadata.PropertyNames.PersonID;
            c.NumericPrecision = 10;
            _columns.Add(c);

            c = new esColumnMetadata(VwEmployeeLookupMetadata.ColumnNames.EmployeeNumber, 1, typeof(System.String), esSystemType.String);
            c.PropertyName = VwEmployeeLookupMetadata.PropertyNames.EmployeeNumber;
            c.CharacterMaxLength = 50;
            c.IsNullable = true;
            _columns.Add(c);

            c = new esColumnMetadata(VwEmployeeLookupMetadata.ColumnNames.EmployeeName, 2, typeof(System.String), esSystemType.String);
            c.PropertyName = VwEmployeeLookupMetadata.PropertyNames.EmployeeName;
            c.CharacterMaxLength = 144;
            c.IsNullable = true;
            _columns.Add(c);

            c = new esColumnMetadata(VwEmployeeLookupMetadata.ColumnNames.SupervisorId, 3, typeof(System.Int32), esSystemType.Int32);
            c.PropertyName = VwEmployeeLookupMetadata.PropertyNames.SupervisorId;
            c.NumericPrecision = 10;
            c.IsNullable = true;
            _columns.Add(c);
        }
        #endregion

        static public VwEmployeeLookupMetadata Meta()
        {
            return meta;
        }

        public Guid DataID
        {
            get { return base._dataID; }
        }

        public bool MultiProviderMode
        {
            get { return false; }
        }

        public esColumnMetadataCollection Columns
        {
            get { return base._columns; }
        }

        #region ColumnNames
        public class ColumnNames
        {
            public const string PersonID = "PersonID";
            public const string EmployeeNumber = "EmployeeNumber";
            public const string EmployeeName = "EmployeeName";
            public const string SupervisorId = "SupervisorId";
        }
        #endregion

        #region PropertyNames
        public class PropertyNames
        {
            public const string PersonID = "PersonID";
            public const string EmployeeNumber = "EmployeeNumber";
            public const string EmployeeName = "EmployeeName";
            public const string SupervisorId = "SupervisorId";
        }
        #endregion

        public esProviderSpecificMetadata GetProviderMetadata(string mapName)
        {
            MapToMeta mapMethod = mapDelegates[mapName];

            if (mapMethod != null)
                return mapMethod(mapName);
            else
                return null;
        }

        #region MAP esDefault

        static private int RegisterDelegateesDefault()
        {
            // This is only executed once per the life of the application
            lock (typeof(VwEmployeeLookupMetadata))
            {
                if (VwEmployeeLookupMetadata.mapDelegates == null)
                {
                    VwEmployeeLookupMetadata.mapDelegates = new Dictionary<string, MapToMeta>();
                }

                if (VwEmployeeLookupMetadata.meta == null)
                {
                    VwEmployeeLookupMetadata.meta = new VwEmployeeLookupMetadata();
                }

                MapToMeta mapMethod = new MapToMeta(meta.esDefault);
                mapDelegates.Add("esDefault", mapMethod);
                mapMethod("esDefault");
            }
            return 0;
        }

        private esProviderSpecificMetadata esDefault(string mapName)
        {
            if (!_providerMetadataMaps.ContainsKey(mapName))
            {
                esProviderSpecificMetadata meta = new esProviderSpecificMetadata();

                meta.AddTypeMap("PersonID", new esTypeMap("int", "System.Int32"));
                meta.AddTypeMap("EmployeeNumber", new esTypeMap("varchar", "System.String"));
                meta.AddTypeMap("EmployeeName", new esTypeMap("varchar", "System.String"));
                meta.AddTypeMap("SupervisorId", new esTypeMap("int", "System.Int32"));


                meta.Source = "VwEmployeeLookup";
                meta.Destination = "VwEmployeeLookup";
                meta.spInsert = "proc_VwEmployeeLookupInsert";
                meta.spUpdate = "proc_VwEmployeeLookupUpdate";
                meta.spDelete = "proc_VwEmployeeLookupDelete";
                meta.spLoadAll = "proc_VwEmployeeLookupLoadAll";
                meta.spLoadByPrimaryKey = "proc_VwEmployeeLookupLoadByPrimaryKey";

                this._providerMetadataMaps["esDefault"] = meta;
            }

            return this._providerMetadataMaps["esDefault"];
        }

        #endregion

        static private VwEmployeeLookupMetadata meta;
        static protected Dictionary<string, MapToMeta> mapDelegates;
        static private int _esDefault = RegisterDelegateesDefault();
    }

}