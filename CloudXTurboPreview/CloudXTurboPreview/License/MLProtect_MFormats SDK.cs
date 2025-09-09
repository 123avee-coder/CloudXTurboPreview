//---------------------------------------------------------------------------
// MLProtect_MFormatsSDK.cs : Personal protection code for the Medialooks License system
//---------------------------------------------------------------------------
// Copyright (c) 2018, Medialooks Soft
// www.medialooks.com (dev@medialooks.com)
//
// Authors: Medialooks Team
// Version: 3.0.0.0
//
//---------------------------------------------------------------------------
// CONFIDENTIAL INFORMATION
//
// This file is Intellectual Property (IP) of Medialooks Soft and is
// strictly confidential. You can gain access to this file only if you
// sign a License Agreement and a Non-Disclosure Agreement (NDA) with
// Medialooks Soft. If you had not signed any of these documents, please
// contact <dev@medialooks.com> immediately.
//
//---------------------------------------------------------------------------
// Usage:
//
// 1. Add the reference to MLProxy.dll (located in the SDK /bin folder) in your C# project
//
// 2. Add this file to the project
//
// 3. Call MFormatsSDKLic.IntializeProtection() method before creating any Medialooks 
//    objects (for e.g. in Form_Load event handler)
//
// 4. Compile the project
//
// IMPORTANT: If you have several Medialooks products, don't forget to initialize
//            protection for all of them. For e.g.
//
//            MPlatformSDKLic.IntializeProtection();
//            DecoderlibLic.IntializeProtection();
//            etc.

using System;

    public class MFormatsSDKLic
    {        
        private static MLPROXYLib.CoMLProxyClass m_objMLProxy;
        private static string strLicInfo = @"[MediaLooks]
License.ProductName=MFormats SDK
License.IssuedTo=Planetcast Media Services Limited
License.CompanyID=287
License.UUID={3051B1C8-1700-4B02-8015-9A94D8696798}
License.Key={3EEC7691-6C11-3140-C50C-98F3EA2C01DD}
License.Name=MFormats Module
License.UpdateExpirationDate=November 21, 2025
License.Edition=io_prof Professional gpu_h264 gpu_pipeline
License.AllowedModule=*.*
License.Signature=36A04C631292463F80980665241B4705EBE7DAB7B17BBD7E2453F61162DF5DF5E36A47A179934FD42792D39ED139B8B20551D70220C6B91D0ED90BF312698F9F37BFC5505C1E0F0828337C032ED23666289620DE1DACCB6B0CF1BE44F6854BADFAF050CC61C20099C751E8DFFA08B95EAEE94ADAA500A438643F15DBA7BAAA93

[MediaLooks]
License.ProductName=MFormats SDK
License.IssuedTo=Planetcast Media Services Limited
License.CompanyID=287
License.UUID={2B7F9BEC-9C3A-479C-9640-15705CF76938}
License.Key={FEE749E7-85F3-426F-6904-D572068F8B34}
License.Name=MFRenderer Module
License.UpdateExpirationDate=November 21, 2025
License.Edition=io_prof Professional gpu_h264 gpu_pipeline
License.AllowedModule=*.*
License.Signature=196BDB1805524D1293488F889A0EC0327285076E27B9EE368355F57DDC3B6A9CB4074E5C07F299ED61757F3EA2453D5A9147DECCF5148CD3F57D097C553F3D1F36AF82A2A4D88FF13E4A0336E3A6EC6BEF68B01002D57AECFE71D260160D70BC6883517CEA6AB2F29A890E19D504AE5EB504A02D54C7E4AB519B0F6AA4371555

[MediaLooks]
License.ProductName=MFormats SDK
License.IssuedTo=Planetcast Media Services Limited
License.CompanyID=287
License.UUID={D9BED21B-1799-413E-BAD3-B6F74DB887B4}
License.Key={7CBEDB44-29BE-EA42-AA72-E4682C524B09}
License.Name=MFReader Module
License.UpdateExpirationDate=November 21, 2025
License.Edition=io_prof Professional gpu_h264 gpu_pipeline
License.AllowedModule=*.*
License.Signature=10D1FD1CCCFCC859D75DEDBB1D94E73AD7CF1955CC0D0CC4EA42E0489969E979CA8E016B045632B4CDBB5A950625EE28E7A5FFDA51A19C9B72D85EB25248013FEFECBF97A52228DEFF5C31A239A777665AE60A78D43B4D206B9E801F6911B3C3DB2FE548705300441F7E2EA74C5CEE0288E6398ACA5AB670FA7349A627EB5519

[MediaLooks]
License.ProductName=MFormats SDK
License.IssuedTo=Planetcast Media Services Limited
License.CompanyID=287
License.UUID={6D9538D0-4B0B-44FC-A823-318066626BB0}
License.Key={9CB231FF-1DA6-FE8B-A8E8-141EE73A90C3}
License.Name=MFWriter Module
License.UpdateExpirationDate=November 21, 2025
License.Edition=io_prof Professional gpu_h264 gpu_pipeline
License.AllowedModule=*.*
License.Signature=E334362187AA467088FB6BC6BD3A56454B7EDCD85E931D0D914CF4513222CBB66BBD9A133AA8E2E49EFC6D94B24DDF4C2BDA6B0801AF1CCBC2A674F96DD975D46943D761A0F88D7E74008EB701CADFC489BAC4F92C1890F90F8F4AF4C38C7EDEC1C2B94C3B33B3409491F7B8388F048F45209F938C09DB1B3E730C7C7DC01023

[MediaLooks]
License.ProductName=MFormats SDK
License.IssuedTo=Planetcast Media Services Limited
License.CompanyID=287
License.UUID={F6BB589A-A8D7-4462-9264-34BA2C1FC43D}
License.Key={18D18E99-14C0-D376-4523-0F7A22964863}
License.Name=Delay internal module
License.UpdateExpirationDate=November 21, 2025
License.Edition=io_prof Professional gpu_h264 gpu_pipeline
License.AllowedModule=*.*
License.Signature=109BEDBF5862A777E8B0C8CCDDDC5C29B78733644ED2BFA37FCF9298D845EACABAF4E17F6094734E93F1BCBE49569E882A2410842B0A30DA6E73024594632CB4C7716211D0AE024E4D227EE5DEA2E189013555A26178D97696F87533E8B00C56CE59ECEFC7D29CADF295C247185D4DAE89BD36665F3D21C1CD47197325D70897

[MediaLooks]
License.ProductName=MFormats SDK
License.IssuedTo=Planetcast Media Services Limited
License.CompanyID=287
License.UUID={5646E419-68EB-4F23-AA8D-45C06B815F2A}
License.Key={55CE6770-B6BD-425F-86B8-9C946775703B}
License.Name=MWebRTC module
License.UpdateExpirationDate=November 21, 2025
License.Edition=Standard gpu_h264 gpu_pipeline
License.AllowedModule=*.*
License.Signature=3C5387D7C6160179237968EE5C4BEC9940DEC86E80214CAD007FA15F540A199B9B6B1D4207218538DA6A9CDA01C52D5CE806E81BB9DB439BD4D7AB9610CED9BC91C3E5AE44750F9144960951AFE88F36289E928EF44B586F5E438A39DA10F29304F57061558EDFE55462D395A872677369422BB2820591ABE32426EE7E4BFA4B

[MediaLooks]
License.ProductName=MFormats SDK
License.IssuedTo=Planetcast Media Services Limited
License.CompanyID=287
License.UUID={9C42C00F-E104-4B86-A47F-F1F510D3AFC6}
License.Key={5A169522-201C-9F5F-AA3A-34BAFFB84B3D}
License.Name=Medialooks DXGI Screen Capture
License.UpdateExpirationDate=November 21, 2025
License.Edition=Standard
License.AllowedModule=*.*
License.Signature=93114E8DF0EFA135FA2B19A21E46DD2AEDA1BAB2B3EA05F00C3EB81B099EAFB65B0CB4347162F36C5F85D3E9057528355146F6DD7580E6C87CD8E830CDCFC5432FAFDC7582A61083BF41A737CFBC4CA9013092F29DD0A57267087C3A8656D264322C69B00DAD3E423E4FAE0DC4F86314D136486C67B5BA51573BEAEE62E7740C

";

		//License initialization
        public static void IntializeProtection()
        {
            if (m_objMLProxy == null)
            {
                // Create MLProxy object 
                m_objMLProxy = new MLPROXYLib.CoMLProxyClass();
                m_objMLProxy.PutString(strLicInfo);                
            }
           UpdatePersonalProtection();
        }

        private static void UpdatePersonalProtection()
        {
            ////////////////////////////////////////////////////////////////////////
            // MediaLooks License secret key
            // Issued to: Planetcast Media Services Limited
            const long _Q1_ = 47419639;
            const long _P1_ = 33875999;
            const long _Q2_ = 58440869;
            const long _P2_ = 44344871;

            try
            {

                int nFirst = 0;
                int nSecond = 0;
                m_objMLProxy.GetData(out nFirst, out  nSecond);

                // Calculate First * Q1 mod P1
                long llFirst = (long)nFirst * _Q1_ % _P1_;
                // Calculate Second * Q2 mod P2
                long llSecond = (long)nSecond * _Q2_ % _P2_;

                uint uRes = SummBits((uint)(llFirst + llSecond));

                // Calculate check value
                long llCheck = (long)(nFirst - 29) * (nFirst - 23) % nSecond;
                // Calculate return value
                int nRand = new Random().Next(0x7FFF);
                int nValue = (int)llCheck + (int)nRand * (uRes > 0 ? 1 : -1);

                m_objMLProxy.SetData(nFirst, nSecond, (int)llCheck, nValue);

            }
            catch (System.Exception) { }

        }

        private static uint SummBits(uint _nValue)
        {
            uint nRes = 0;
            while (_nValue > 0)
            {
                nRes += (_nValue & 1);
                _nValue >>= 1;
            }

            return nRes % 2;
        }
    }